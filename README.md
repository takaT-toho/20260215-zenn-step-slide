<div align="center">

# Step Slide

### 「質問してください」はもう要らない。質問が自然に生まれる場をつくる。

**スライド × スマホ × AI で、会議のインタラクションを変えるリアルタイムエンジン**

[![ASP.NET Core](https://img.shields.io/badge/ASP.NET%20Core-10.0-512BD4?logo=dotnet&logoColor=white)](#技術スタック)
[![React](https://img.shields.io/badge/React-19-61DAFB?logo=react&logoColor=black)](#技術スタック)
[![PostgreSQL](https://img.shields.io/badge/PostgreSQL-15-4169E1?logo=postgresql&logoColor=white)](#技術スタック)
[![SignalR](https://img.shields.io/badge/SignalR-WebSocket-512BD4?logo=dotnet&logoColor=white)](#技術スタック)
[![Docker](https://img.shields.io/badge/Docker-Compose-2496ED?logo=docker&logoColor=white)](#getting-started)
[![License](https://img.shields.io/badge/License-MIT-green.svg)](#ライセンス)

</div>

---

## 解決する課題

> **「何か質問はありますか？」── 返ってくるのは、沈黙。**

情報共有会・勉強会・自己紹介 ── 組織にはスライドを使って何かを共有する場が数多くあります。企画者は双方向のやり取りを期待して「質問はありますか？」と問いかけますが、手が挙がることは稀です。

参加者にやる気がないわけではありません。**質問を完成させて、自分の名前で投稿するハードルが高すぎる**のです。

```
1. 「あれ？」と引っかかる ← ここまでは多くの人に起きている
2. 言語化しようとして詰まる
3. 推敲しているうちに話題が進む
4. 他の人の質問と比べて萎縮する
5. 結局、投稿しない
```

Step Slide は、この **「あれ？」から質問投稿までの距離を 5 つの小さなステップに分解** することで、誰もが自然と質問に辿り着ける環境をつくります。

---

## 特徴

<table>
<tr>
<td width="50%">

### 📌 ピンを打つだけで参加
スマホでスライドの気になる箇所をタップ。理由の言語化は不要。「あれ？」の感覚をそのまま記録できます。

</td>
<td width="50%">

### 🏷️ タグで引っかかりを分類
「わからない」「本当？」「例えば？」「なぜ？」「それで？」「他の人は？」── 6 つの選択肢から選ぶだけ。自由記述は不要です。

</td>
</tr>
<tr>
<td width="50%">

### 🤝 同じ疑問を持つ人を自動マッチング
同じスライドの同じ位置に、同じタグでピンを打った人をリアルタイムに検出。「自分だけかも」という不安を解消します。

</td>
<td width="50%">

### 🤖 AI が質問文を生成
Vertex AI（Gemini）がスライドの内容とタグをもとに質問候補を 3 つ提案。候補から選ぶだけで質問が完成します。

</td>
</tr>
<tr>
<td width="50%">

### 🔥 リアルタイムヒートマップ
発表者の画面に、参加者の関心が集まっている箇所をヒートマップで可視化。進行中の説明補足や質疑応答の調整に活用できます。

</td>
<td width="50%">

### 🔒 完全匿名 & オンプレミス対応
質問は「参加者 N 名からの質問」として投稿。個人名は出ません。Docker Compose 一発で社内サーバーだけでも完結します。

</td>
</tr>
</table>

---

## 仕組み ── 5 つのマイクロステップ

```
参加者のスマホ                    システム                     発表者の画面
─────────────────────────────────────────────────────────────────────────────

Step 1  スライドをタップ ──────→  ピン保存                  ヒートマップに反映
                                     │
Step 2  タグを選択 ───────────→  タグ付与 & 類似ピン検索
                                     │
Step 3        ←── マッチ通知 ──  クラスタ判定 ──→           マッチ状況を表示
                                     │
Step 4  ハイタッチ ───────────→  AI が質問候補を生成
                                     │
Step 5  候補を選んで投稿 ─────→  「N名からの質問」 ──────→  質問一覧に表示
```

---

## Before / After

| | Before（従来の会議） | After（Step Slide 導入後） |
|:---|:---|:---|
| **参加者の行動** | 質問文をゼロから書いて自分の名前で投稿 | スライドをタップして、タグを選ぶだけ |
| **心理的ハードル** | 「的外れかも」「うまく言えない」で断念 | 匿名 & 同じ疑問の人がいる安心感 |
| **質問の偏り** | いつも同じ数人だけが質問 | 全員がタップで参加、質問が分散 |
| **企画者の視界** | 聴衆の反応が見えないまま進行 | ヒートマップで関心をリアルタイム把握 |

---

## 技術スタック

| レイヤー | 技術 | バージョン |
|:---|:---|:---|
| **Frontend** | React + TypeScript + Vite | React 19 / Vite 7 |
| **状態管理** | Zustand | 5.0 |
| **リアルタイム通信** | SignalR (`@microsoft/signalr`) | 10.0 |
| **Backend** | ASP.NET Core Web API | .NET 10 |
| **ORM** | Entity Framework Core | 10 |
| **Database** | PostgreSQL | 15 |
| **AI** | Vertex AI (Gemini 2.5 Flash Lite) | ― |
| **インフラ** | Cloud Run / Cloud SQL / Cloud Storage / Secret Manager | ― |
| **コンテナ** | Docker + Docker Compose | ― |

### LLM Adapter パターン

設定 1 行で AI の接続先を切り替えられます。LLM がなくても基本機能はすべて動作します。

```
Vertex AI (Gemini)  ─┐
Google AI Studio    ─┤
Azure OpenAI        ─┼─→  ILlmProvider  ─→  質問候補の生成
OpenAI              ─┤
LLM なし（テンプレート）─┘
```

```env
# .env で切り替え
LLM_PROVIDER=GoogleGemini     # or OpenAI / AzureOpenAI / NoLlm
GEMINI_MODEL=gemini-2.5-flash-lite
```

---

## アーキテクチャ

```
┌──────────────┐    ┌──────────────┐
│  📱 参加者    │    │  🖥️ 発表者    │
│  (スマホ)     │    │  (ブラウザ)    │
└──────┬───────┘    └──────┬───────┘
       │  HTTPS            │  HTTPS
       └────────┬──────────┘
                ▼
     ┌────────────────────┐
     │  Frontend           │
     │  React 19 + Vite    │
     │  (Nginx)            │
     └─────────┬──────────┘
               │  API / WebSocket
               ▼
     ┌────────────────────┐     ┌─────────────────┐
     │  Backend            │────→│  Vertex AI       │
     │  ASP.NET Core 10    │     │  Gemini API      │
     │  SignalR Hub        │     └─────────────────┘
     └─────────┬──────────┘
               │  EF Core
               ▼
     ┌────────────────────┐
     │  PostgreSQL 15      │
     └────────────────────┘
```

---

## Getting Started

### 必要なもの

- **Docker Desktop**（または Docker Engine + Compose）

> .NET 10 SDK / Node.js はローカル開発時のみ必要です。

### Docker で起動（推奨）

```bash
docker compose up --build
```

| サービス | URL |
|:---|:---|
| Frontend | http://localhost:3000/admin |
| Backend API | http://localhost:5000 |

### AI（Gemini）を有効にする場合

プロジェクトルートに `.env` を作成します。

```env
LLM_PROVIDER=GoogleGemini
GEMINI_API_KEY=your-api-key
GEMINI_MODEL=gemini-2.5-flash-lite
```

> AI なしでも動作します。その場合、事前定義テンプレートが質問候補として使用されます。

### ローカル開発

<details>
<summary>Backend（ASP.NET Core）</summary>

```bash
cd backend
dotnet run --project Stepwise.API
```

</details>

<details>
<summary>Frontend（React + Vite）</summary>

```bash
cd frontend
npm install
npm run dev
```

</details>

---

## 利用の流れ

```
1. 企画者が管理画面からセッションを作成し、スライドをアップロード
2. 発表者の画面にスライドと QR コードが表示される
3. 参加者はスマホで QR コードをスキャンしてアクセス（アプリ不要）
4. 各自のスマホにスライドが表示され、ピンを打てるようになる
5. ピン → タグ → マッチング → AI 質問生成 → 投稿の流れで質問が生まれる
```

---

## 今後の展望

| カテゴリ | 内容 |
|:---|:---|
| **AI レコメンド** | ピン・タグの集中状況から「今この質問に応えると効果的」と AI が発表者に提案 |
| **会後レポート** | 関心の集中度・タグ分布・生まれた質問を自動レポート化 |
| **Slack / Teams 連携** | 投稿された質問を社内チャットに自動転送 |
| **多言語対応** | UI・タグの英語/中国語切り替え |
| **Redis バックプレーン** | SignalR の複数インスタンス間でのイベント共有 |
| **CI/CD** | Cloud Build による自動ビルド・デプロイ |

---

## ライセンス

MIT License

---

<div align="center">

**「質問してください」と言う代わりに、質問が生まれる環境を。**

</div>
