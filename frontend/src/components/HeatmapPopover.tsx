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

export const HeatmapPopover: React.FC = () => {
    const {
        showHeatmapPopover,
        setShowHeatmapPopover,
        heatmapPopoverPosition,
        setHeatmapPopoverPosition,
        nearbyItems,
        setNearbyItems,
        currentSlide,
        setAwaitingTagSelection,
    } = useAppStore();
    const { joinQuestion, joinPin, joinPinAndPost, pinSlide } = useSignalR();

    // ピンに乗っかる際の選択状態
    const [selectedPinForJoin, setSelectedPinForJoin] = useState<{
        tagId: number;
        tagName: string;
        x: number;
        y: number;
    } | null>(null);
    const [joinQuestionText, setJoinQuestionText] = useState('');
    const [joinMode, setJoinMode] = useState<'select' | 'post' | 'join'>('select');

    if (!showHeatmapPopover || !heatmapPopoverPosition || !nearbyItems) return null;

    const { pins, questions } = nearbyItems;
    const hasItems = pins.length > 0 || questions.length > 0;

    const handleClose = () => {
        setShowHeatmapPopover(false);
        setHeatmapPopoverPosition(null);
        setNearbyItems(null);
        setSelectedPinForJoin(null);
        setJoinQuestionText('');
        setJoinMode('select');
    };

    const handleJoinQuestion = async (questionId: string) => {
        await joinQuestion(questionId);
        handleClose();
    };

    const handleSelectPinToJoin = (pin: typeof pins[0]) => {
        setSelectedPinForJoin({
            tagId: pin.tagId,
            tagName: pin.tagName,
            x: pin.x,
            y: pin.y,
        });
        setJoinQuestionText(defaultQuestionTexts[pin.tagId] || defaultQuestionTexts[4]);
        setJoinMode('select');
    };

    // 乗っかるだけ（軽量 - ピンを作成するのみ、質問は作成しない）
    const handleQuickJoin = async () => {
        if (!selectedPinForJoin) return;
        await joinPin(
            currentSlide,
            selectedPinForJoin.x,
            selectedPinForJoin.y,
            selectedPinForJoin.tagId
        );
        handleClose();
    };

    const handleJoinPinAndPost = async () => {
        if (!selectedPinForJoin || !joinQuestionText.trim()) return;
        await joinPinAndPost(
            currentSlide,
            selectedPinForJoin.x,
            selectedPinForJoin.y,
            selectedPinForJoin.tagId,
            joinQuestionText.trim()
        );
        handleClose();
    };

    const handleCreateNewPin = async () => {
        // 新規ピンを作成 → タグ選択モーダルへ
        setAwaitingTagSelection(true);
        await pinSlide(currentSlide, heatmapPopoverPosition.x, heatmapPopoverPosition.y);
        handleClose();
    };

    const handleBackToList = () => {
        setSelectedPinForJoin(null);
        setJoinQuestionText('');
        setJoinMode('select');
    };

    // ポップオーバーの位置を計算
    const popoverStyle: React.CSSProperties = {
        position: 'fixed',
        left: Math.min(heatmapPopoverPosition.screenX, window.innerWidth - 320),
        top: Math.min(heatmapPopoverPosition.screenY + 10, window.innerHeight - 400),
        zIndex: 1000,
    };

    return (
        <>
            {/* 背景オーバーレイ */}
            <div
                style={{
                    position: 'fixed',
                    inset: 0,
                    zIndex: 999,
                }}
                onClick={handleClose}
            />

            {/* ポップオーバー本体 */}
            <div className="heatmap-popover" style={popoverStyle}>
                {!selectedPinForJoin ? (
                    // メインリスト表示
                    <>
                        <div className="popover-header">
                            <h4>この付近の疑問 ({pins.length + questions.length}件)</h4>
                            <button className="popover-close" onClick={handleClose}>×</button>
                        </div>

                        <div className="popover-content">
                            {!hasItems ? (
                                <p className="popover-empty">付近に疑問はありません</p>
                            ) : (
                                <>
                                    {/* ピン一覧 */}
                                    {pins.map((pin) => (
                                        <div key={pin.id} className="popover-item pin-item">
                                            <div className="item-icon">📌</div>
                                            <div className="item-content">
                                                <div className="item-title">{pin.tagName}</div>
                                                <div className="item-meta">{pin.contributorCount}人が興味あり</div>
                                            </div>
                                            <button
                                                className="btn btn-sm btn-primary"
                                                onClick={() => handleSelectPinToJoin(pin)}
                                            >
                                                乗っかる
                                            </button>
                                        </div>
                                    ))}

                                    {/* 質問一覧 */}
                                    {questions.map((q) => (
                                        <div key={q.id} className="popover-item question-item">
                                            <div className="item-icon">❓</div>
                                            <div className="item-content">
                                                <div className="item-title">{q.content.length > 30 ? q.content.slice(0, 30) + '...' : q.content}</div>
                                                <div className="item-meta">{q.contributorCount}人が投稿</div>
                                            </div>
                                            <button
                                                className="btn btn-sm btn-primary"
                                                onClick={() => handleJoinQuestion(q.id)}
                                            >
                                                乗っかる
                                            </button>
                                        </div>
                                    ))}
                                </>
                            )}
                        </div>

                        <div className="popover-footer">
                            <button
                                className="btn btn-secondary btn-block"
                                onClick={handleCreateNewPin}
                            >
                                ＋ ここに新規ピンを作成
                            </button>
                        </div>
                    </>
                ) : (
                    // ピンに乗っかる詳細
                    <>
                        <div className="popover-header">
                            <button className="btn btn-sm btn-secondary" onClick={handleBackToList}>
                                ← 戻る
                            </button>
                            <span className="tag-badge">{selectedPinForJoin.tagName}</span>
                        </div>

                        <div className="popover-content">
                            <p style={{ color: '#94a3b8', fontSize: '0.85rem', marginBottom: '0.5rem' }}>
                                どのように乗っかりますか？
                            </p>

                            <div className="join-options">
                                <button
                                    className={`join-option ${joinMode === 'join' ? 'active' : ''}`}
                                    onClick={() => handleQuickJoin()}
                                >
                                    <strong>乗っかる</strong>
                                    <span>この疑問に興味があることを表明</span>
                                </button>
                                <button
                                    className={`join-option ${joinMode === 'post' ? 'active' : ''}`}
                                    onClick={() => setJoinMode('post')}
                                >
                                    <strong>質問を作成する</strong>
                                    <span>質問文を入力して投稿</span>
                                </button>
                            </div>

                            {joinMode === 'post' && (
                                <>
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
                                        value={joinQuestionText}
                                        onChange={(e) => setJoinQuestionText(e.target.value)}
                                        placeholder="質問内容を入力"
                                    />
                                </>
                            )}
                        </div>

                        {joinMode === 'post' && (
                            <div className="popover-footer">
                                <button
                                    className="btn btn-primary btn-block"
                                    onClick={handleJoinPinAndPost}
                                    disabled={!joinQuestionText.trim()}
                                >
                                    乗っかって投稿する
                                </button>
                            </div>
                        )}
                    </>
                )}
            </div>
        </>
    );
};
