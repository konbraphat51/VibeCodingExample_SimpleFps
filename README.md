# 3D Primitive FPS Game (Unity WebGL Demo)

バイブコーディングのデモンストレーション用に作成された一人称視点3D FPSゲームです。
Unity CLI経由ですべてのセットアップ・シーン生成・WebGLビルドを実行しています。

---

## 🌐 公開URL（エンドポイント切り替え）

GitHub Pagesにて、**完成版** と **バグ再現版** の2つのエンドポイントを公開しています。ページ上部のナビゲーションボタンからもワンクリックで切り替え可能です。

- ✨ **完成版 (Fixed Version)**:  
  👉 **https://konbraphat51.github.io/VibeCodingExample_SimpleFps/**  
  白色の床・壁・障害物、正常な当たり判定、赤い敵の3点バースト射撃とHP/難易度システムが完全動作するバージョンです。

- ⚠️ **バグ再現版 (Buggy Reproduction Demo)**:  
  👉 **https://konbraphat51.github.io/VibeCodingExample_SimpleFps/bug/**  
  WebGLビルド時のManaged Code Strippingによってコライダー（物理衝突）とシェーダーが欠落し、**「全オブジェクトがショッキングピンクになり、プレイヤーが自由落下を始める」初期バグ状態を忠実に再現**したデモです。

- 📝 **デバッグ詳細レポート**:  
  [DEBUG_REPORT.md](DEBUG_REPORT.md) にて原因（Code Stripping / Shader Missing）と解決策を詳細解説しています。

---

## 🎮 ゲーム仕様
- **ステージ**: 40m四方の白色アリーナ。ランダムに配置された白色Cubeの障害物が遮蔽物として機能します。
- **敵**: 赤いCapsule。プレイヤーを常に捕捉・旋回し、3点バースト射撃を撃ち続けます。プレイヤーの弾丸1発で撃破。
- **プレイヤー**:
  - 移動: `WASD` / ジャンプ: `Space`
  - 視点: マウス / 射撃: マウス左クリック
  - 最大被弾数: 3回（被弾時に1.5秒の無敵時間・画面フラッシュ演出）
  - ステージ上の敵を全滅させるとステージクリア！
- **難易度**:
  - `1`: Easy (敵5体 / 弾速緩やか / 障害物多め)
  - `2`: Normal (敵8体 / 標準)
  - `3`: Hard (敵14体 / 高弾速 / 短インターバル)
  - `R`: いつでもリトライ・再生成

---

## 🚀 GitHub Pages への公開手順

本リポジトリの `docs/` フォルダに WebGL ビルド一式（`.nojekyll` 付き、非圧縮で直接配信可能）が出力されています。

1. **GitHubリポジトリを作成し、コードをプッシュ**:
   ```bash
   git init
   git add .
   git commit -m "feat: Add FPS Game with WebGL build for GitHub Pages"
   git branch -M main
   git remote add origin https://github.com/<your-username>/<your-repo-name>.git
   git push -u origin main
   ```

2. **GitHub Pages を設定**:
   - GitHubリポジトリの **Settings** タブを開きます。
   - 左サイドバーの **Pages** を選択します。
   - **Build and deployment** の Source で **Deploy from a branch** を選択。
   - Branch: `main` / Folder: `/docs` を選択して **Save** をクリックします。

3. **公開完了**:
   数分で `https://<your-username>.github.io/<your-repo-name>/` にアクセスしてブラウザ上で直接プレイ可能になります！
