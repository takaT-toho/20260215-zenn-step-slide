import React, { useState } from 'react';
import { useAppStore } from '../store/useAppStore';
import { useSignalR } from '../hooks/useSignalR';

// タグごとのデフォルト質問文
const defaultQuestionTexts: Record<number, string> = {
    1: "この部分の用語・定義がわかりません",
    2: "なぜこうなるのか、理由・根拠を知りたいです",
    3: "具体的な例を教えてほしいです",
    4: "この部分について質問があります",
};

export const SimilarPinsNotification: React.FC = () => {
    const { similarPinsNotification, setSimilarPinsNotification, currentSlide } = useAppStore();
    const { joinPinAndPost } = useSignalR();

    const [showJoinOptions, setShowJoinOptions] = useState(false);
    const [questionText, setQuestionText] = useState('');

    if (!similarPinsNotification) return null;

    const handleClose = () => {
        setSimilarPinsNotification(null);
        setShowJoinOptions(false);
        setQuestionText('');
    };

    const handleKeepMyPin = () => {
        // 自分のピンをそのまま維持
        handleClose();
    };

    const handleJoin = () => {
        // 乗っかるオプションを表示
        setShowJoinOptions(true);
        setQuestionText(defaultQuestionTexts[similarPinsNotification.tagId] || defaultQuestionTexts[4]);
    };

    const handleJoinAndPost = async () => {
        if (!questionText.trim()) return;

        await joinPinAndPost(
            currentSlide,
            similarPinsNotification.x,
            similarPinsNotification.y,
            similarPinsNotification.tagId,
            questionText.trim()
        );
        handleClose();
    };

    return (
        <div className="similar-pins-toast">
            {!showJoinOptions ? (
                // 初期表示
                <>
                    <div className="toast-icon">💡</div>
                    <div className="toast-content">
                        <div className="toast-title">他の人も興味があります！</div>
                        <div className="toast-message">
                            同じ場所で「{similarPinsNotification.tagName}」に
                            興味を持っている人が{similarPinsNotification.similarCount}人います
                        </div>
                    </div>
                    <div className="toast-actions">
                        <button
                            className="btn btn-primary"
                            onClick={handleJoin}
                        >
                            乗っかる
                        </button>
                        <button
                            className="btn btn-secondary"
                            onClick={handleKeepMyPin}
                        >
                            自分のピンを立てる
                        </button>
                    </div>
                </>
            ) : (
                // 乗っかりオプション（すぐ投稿のみ）
                <>
                    <div className="toast-header">
                        <button className="btn btn-sm btn-secondary" onClick={() => setShowJoinOptions(false)}>
                            ← 戻る
                        </button>
                        <span className="tag-badge">{similarPinsNotification.tagName}</span>
                        <button className="toast-close" onClick={handleClose}>×</button>
                    </div>

                    <div className="toast-content">
                        <p style={{ color: '#94a3b8', fontSize: '0.85rem', marginTop: '1rem', marginBottom: '0.5rem' }}>
                            質問内容（編集できます）
                        </p>
                        <textarea
                            className="glass-input"
                            style={{
                                width: '100%',
                                minHeight: '60px',
                                resize: 'vertical',
                                boxSizing: 'border-box'
                            }}
                            value={questionText}
                            onChange={(e) => setQuestionText(e.target.value)}
                            placeholder="質問内容を入力"
                        />
                    </div>

                    <div className="toast-actions">
                        <button
                            className="btn btn-primary btn-block"
                            onClick={handleJoinAndPost}
                            disabled={!questionText.trim()}
                        >
                            乗っかって投稿する
                        </button>
                    </div>
                </>
            )}
        </div>
    );
};
