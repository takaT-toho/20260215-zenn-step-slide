import React, { useState } from 'react';
import { useAppStore } from '../store/useAppStore';
import { useSignalR } from '../hooks/useSignalR';
import type { Tag } from '../types';

// タグごとのデフォルト質問文
const defaultQuestionTexts: Record<number, string> = {
    1: "この部分の用語・定義がわかりません",
    2: "なぜこうなるのか、理由・根拠を知りたいです",
    3: "具体的な例を教えてほしいです",
    4: "この部分について質問があります",
};

export const TagSelector: React.FC = () => {
    const {
        showTagSelector,
        setShowTagSelector,
        selectedPinId,
        setSelectedPinId,
        availableTags,
        pins,
        currentSlide,
        setShowCustomQuestionInput,
        setPendingPinPosition,
    } = useAppStore();
    const { assignTag, createAttentionMark, postQuestionDirect, deletePin } = useSignalR();

    // 選択されたタグの状態
    const [selectedTag, setSelectedTag] = useState<Tag | null>(null);
    // 質問文の状態
    const [questionText, setQuestionText] = useState('');

    if (!showTagSelector || !selectedPinId) return null;

    // 選択中のピンを取得
    const selectedPin = pins.find(p => p.id === selectedPinId);

    // タグを選択（まだ確定しない）
    const handleTagSelect = (tag: Tag) => {
        setSelectedTag(tag);
        setQuestionText(defaultQuestionTexts[tag.id] || defaultQuestionTexts[4]);
    };

    // 「ピンを立てる」- タグを付けてマッチ待ち
    const handlePinOnly = async () => {
        if (!selectedTag) return;
        await assignTag(selectedPinId, selectedTag.id);
        resetAndClose();
    };

    // 「質問を投稿する」- 即座に質問として投稿
    const handlePostQuestion = async () => {
        if (!selectedTag || !selectedPin || !questionText.trim()) return;

        // 元のピンをバックエンドから削除（新しいピンが作成されるため）
        await deletePin(selectedPinId);

        // 質問を直接投稿
        await postQuestionDirect(
            currentSlide,
            selectedPin.x,
            selectedPin.y,
            selectedTag.id,
            questionText.trim()
        );

        resetAndClose();
    };

    // 「その他」- 自分で質問を書く
    const handleCustomQuestion = async () => {
        if (selectedPin) {
            setPendingPinPosition({ x: selectedPin.x, y: selectedPin.y });
            await deletePin(selectedPinId);
        }
        resetAndClose();
        setShowCustomQuestionInput(true);
    };

    // 「気になる」- まだ質問にしない
    const handleAttentionMark = async () => {
        if (selectedPin) {
            await deletePin(selectedPinId);
            await createAttentionMark(currentSlide, selectedPin.x, selectedPin.y);
        }
        resetAndClose();
    };

    // タグ選択に戻る
    const handleBackToTags = () => {
        setSelectedTag(null);
        setQuestionText('');
    };

    // モーダルを閉じる
    const handleClose = async () => {
        await deletePin(selectedPinId);
        resetAndClose();
    };

    // 状態をリセットしてモーダルを閉じる
    const resetAndClose = () => {
        setSelectedTag(null);
        setQuestionText('');
        setShowTagSelector(false);
        setSelectedPinId(null);
    };

    return (
        <div className="overlay-backdrop">
            <div className="glass-modal">
                {!selectedTag ? (
                    // Step 1: タグ選択
                    <>
                        <h3 style={{ marginTop: 0, marginBottom: '0.5rem' }}>どんな疑問ですか？</h3>
                        <p style={{ color: '#94a3b8', fontSize: '0.9rem', marginBottom: '1rem' }}>
                            気になった理由を教えてください
                        </p>

                        <div className="tag-grid">
                            {availableTags.map(tag => (
                                <button
                                    key={tag.id}
                                    className="tag-btn"
                                    onClick={() => handleTagSelect(tag)}
                                >
                                    <strong>{tag.nameJa}</strong>
                                    <span>{tag.descriptionJa}</span>
                                </button>
                            ))}
                        </div>

                        {/* 追加オプション */}
                        <div style={{
                            borderTop: '1px solid rgba(255,255,255,0.1)',
                            marginTop: '1rem',
                            paddingTop: '1rem',
                            display: 'flex',
                            gap: '0.5rem'
                        }}>
                            <button
                                className="tag-btn"
                                style={{ flex: 1 }}
                                onClick={handleCustomQuestion}
                            >
                                <strong>その他...</strong>
                                <span>自分で質問を書く</span>
                            </button>
                            <button
                                className="tag-btn attention-btn"
                                style={{ flex: 1 }}
                                onClick={handleAttentionMark}
                            >
                                <strong>気になる</strong>
                                <span>まだ質問にしない</span>
                            </button>
                        </div>

                        <button
                            className="btn btn-secondary btn-block"
                            style={{ marginTop: '1rem' }}
                            onClick={handleClose}
                        >
                            キャンセル
                        </button>
                    </>
                ) : (
                    // Step 2: アクション選択
                    <>
                        <div style={{ display: 'flex', alignItems: 'center', gap: '0.5rem', marginBottom: '1rem' }}>
                            <button
                                className="btn btn-secondary"
                                style={{ padding: '0.4rem 0.8rem' }}
                                onClick={handleBackToTags}
                            >
                                ← 戻る
                            </button>
                            <h3 style={{ margin: 0 }}>
                                <span style={{
                                    background: 'rgba(56, 189, 248, 0.2)',
                                    color: '#38bdf8',
                                    padding: '0.2rem 0.6rem',
                                    borderRadius: '4px',
                                    fontSize: '0.9rem'
                                }}>
                                    {selectedTag.nameJa}
                                </span>
                            </h3>
                        </div>

                        <p style={{ color: '#94a3b8', fontSize: '0.9rem', marginBottom: '0.5rem' }}>
                            質問内容（編集できます）
                        </p>
                        <textarea
                            className="glass-input"
                            style={{
                                width: '100%',
                                minHeight: '80px',
                                resize: 'vertical',
                                marginBottom: '1rem',
                                boxSizing: 'border-box'
                            }}
                            value={questionText}
                            onChange={(e) => setQuestionText(e.target.value)}
                            placeholder="質問内容を入力してください"
                        />

                        <div style={{
                            display: 'flex',
                            gap: '0.75rem',
                            marginBottom: '1rem'
                        }}>
                            <button
                                className="btn"
                                style={{
                                    flex: 1,
                                    flexDirection: 'column',
                                    padding: '1rem',
                                    background: 'linear-gradient(135deg, #fb923c, #ea580c)',
                                    color: 'white',
                                    boxShadow: '0 4px 12px rgba(234, 88, 12, 0.3)',
                                }}
                                onClick={handlePinOnly}
                            >
                                <strong style={{ display: 'block', marginBottom: '0.25rem' }}>ピンを立てる</strong>
                                <span style={{ fontSize: '0.75rem', opacity: 0.8 }}>
                                    他の人とマッチするまで待つ
                                </span>
                            </button>
                            <button
                                className="btn btn-primary"
                                style={{ flex: 1, flexDirection: 'column', padding: '1rem' }}
                                onClick={handlePostQuestion}
                                disabled={!questionText.trim()}
                            >
                                <strong style={{ display: 'block', marginBottom: '0.25rem' }}>質問を投稿</strong>
                                <span style={{ fontSize: '0.75rem', opacity: 0.8 }}>
                                    今すぐ質問一覧に追加
                                </span>
                            </button>
                        </div>

                        <button
                            className="btn btn-secondary btn-block"
                            onClick={handleClose}
                        >
                            キャンセル
                        </button>
                    </>
                )}
            </div>
        </div>
    );
};
