# バイブコーディング・デバッグ記録 (Debug Report)

このドキュメントは、バイブコーディングワークショップにおける「AIエージェントによる自律的デバッグと原因究明」の実例資料です。

---

## 1. 発生した問題（Issue）

GitHub Pages上でUnity WebGLビルドを実行した際、以下の現象が発生：
1. **画面上のオブジェクトがショッキングピンク（マゼンタ）になる**
2. **プレイヤーが足場に着地できず、奈落へ自由落下し続ける**

> 参照ブランチ: [`bug-pink-and-falling`](https://github.com/konbraphat51/VibeCodingExample_SimpleFps/tree/bug-pink-and-falling) にバグ発生時の状態を保存しています。

---

## 2. ブラウザコンソールログの調査結果

ブラウザ検証ツール（Browser Subagent）により、以下の実行時エラーを特定：

```
1. Can't add component because class 'BoxCollider' doesn't exist!
2. Can't add component because class 'CapsuleCollider' doesn't exist!
3. Tag: Enemy is not defined.
4. ArgumentNullException: Value cannot be null. Parameter name: shader
5. Can't add component because class 'SphereCollider' doesn't exist!
```

---

## 3. 原因の技術的分析

### ① ショッキングピンク & `ArgumentNullException: shader`
- **原因**: Unity WebGLビルドでは、ビルドサイズ削減のためのアセットストリッピングが行われます。スクリプト内で `new Material(Shader.Find("Standard"))` と動的探索していたため、ビルド時に「Standardシェーダーは不要」と判定されて除外され、実行時に `null` となっていました。
- **影響**: シェーダーが欠落したマテリアルはUnity標準仕様として「マゼンタ（ピンク）」で描画されます。

### ② 自由落下 & `class 'BoxCollider' doesn't exist!`
- **原因**: Unityの **Managed Code Stripping** により、シーン内で静的にアサインされていないコンポーネント（`BoxCollider`, `CapsuleCollider`, `SphereCollider`）が「未使用のC#コード / ネイティブモジュール」とみなされ、エンジンコードからストリップ（削ぎ落とし）されていました。
- **影響**: `GameObject.CreatePrimitive(PrimitiveType.Cube)` を実行しても内部でコライダーが追加できず、床の当たり判定が完全に消滅。プレイヤーが床をすり抜けて落下しました。

### ③ `Tag: Enemy is not defined.`
- **原因**: プロジェクトの `TagManager.asset` に `"Enemy"` タグが未登録のまま `gameObject.tag = "Enemy"` を実行したため、タグ例外が発生し、ステージ生成ループが中断していました。

---

## 4. 実施した恒久対策

| 項目 | 対策内容 | ファイル |
| :--- | :--- | :--- |
| **ストリッピング防止** | `Assets/link.xml` を追加し、`UnityEngine.PhysicsModule` などの主要モジュールを保持するよう指定。また `PlayerSettings.stripEngineCode = false;` を適用。 | `Assets/link.xml` |
| **マテリアル永続化** | `Assets/Resources/Materials/` に `Mat_White`, `Mat_Obstacle`, `Mat_Enemy`, `Mat_PlayerBullet`, `Mat_EnemyBullet` をディスク保存し、`Resources.Load` でロード。 | `Assets/Resources/Materials/*.mat`, `SceneBuilder.cs` |
| **静的床と落下防止** | 床（厚さ2m）と外壁をシーンにあらかじめ静的配置。`PlayerController` に落下検知セーフティネット（Y < -4m でステージ上へ復帰）を実装。 | `SceneBuilder.cs`, `PlayerController.cs` |
| **タグの登録** | `TagManager.asset` に `"Enemy"` を追加し、コード側でも `GetComponent` による安全な判定に改善。 | `TagManager.asset`, `EnemyController.cs`, `Bullet.cs` |

---

## 5. デモでの解説ポイント
- **「ローカルのエディタでは動くのにWebGLで壊れる」典型例**: ストリッピングとシェーダー除外はUnity Web開発で最も頻発するトラブルです。
- **自律的デバッグの強み**: ブラウザのコンソールログを直接キャプチャして「コライダーの欠落」と「シェーダーのNull」を特定し、`link.xml` や `Resources` 設計へ即座にリファクタリングして解決できる点を示せます。
