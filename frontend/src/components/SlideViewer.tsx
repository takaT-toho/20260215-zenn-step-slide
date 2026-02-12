import React, { useRef, useState, useEffect, useCallback } from 'react';
import { useAppStore } from '../store/useAppStore';
import { useSignalR } from '../hooks/useSignalR';
import { PinMarker } from './PinMarker';
import { RegionEditor } from './RegionEditor';
import { HeatmapPopover } from './HeatmapPopover';

const API_URL = import.meta.env.VITE_API_URL || 'http://localhost:5000';

interface SlideViewerProps {
    isReadOnly?: boolean;
}

export const SlideViewer: React.FC<SlideViewerProps> = ({ isReadOnly = false }) => {
    const {
        sessionId, currentSlide, totalSlides, slideAspectRatio, pins, isPresenterMode,
        selectedQuestion, setSelectedPinId, setShowTagSelector, heatmapPoints,
        interestHeatmapPoints, showInterestHeatmap, toggleInterestHeatmap,
        setShowHeatmapPopover, setHeatmapPopoverPosition, setAwaitingTagSelection,
        showTagSelector, showHeatmapPopover, showCustomQuestionInput, showQuestionCreation, similarPinsNotification
    } = useAppStore();
    const { pinSlide, convertAttentionToQuestion, getNearbyItems } = useSignalR();

    // モーダルが表示されているかどうか
    const isModalOpen = showTagSelector || showHeatmapPopover || showCustomQuestionInput || showQuestionCreation || similarPinsNotification !== null;
    const containerRef = useRef<HTMLDivElement>(null);
    const [imageLoading, setImageLoading] = useState(true);
    const [imageError, setImageError] = useState(false);

    // 通常のピン（question, custom）のみをフィルタ
    const currentPins = pins.filter(p => p.slideNumber === currentSlide && p.type !== 'attention');
    // 現在のスライドのヒートマップポイント
    const currentHeatmap = heatmapPoints[currentSlide] || [];
    // 現在のスライドの興味ヒートマップポイント
    const currentInterestHeatmap = interestHeatmapPoints[currentSlide] || [];

    // Show highlight for selected question on current slide
    const showQuestionHighlight = selectedQuestion && selectedQuestion.slideNumber === currentSlide;

    // Slide image URL
    console.log('SlideViewer state:', { sessionId, totalSlides, currentSlide, slideAspectRatio });
    const slideImageUrl = sessionId && totalSlides > 0
        ? `${API_URL}/api/sessions/${sessionId}/slides/${currentSlide}`
        : null;
    console.log('slideImageUrl:', slideImageUrl, 'imageError:', imageError, 'imageLoading:', imageLoading);

    // Reset loading/error state when slide URL changes
    useEffect(() => {
        if (slideImageUrl) {
            setImageLoading(true);
            setImageError(false);
        }
    }, [slideImageUrl]);

    const handleSlideClick = async (e: React.MouseEvent<HTMLDivElement>) => {
        // Don't create pins in presenter mode, read-only mode, or when modal is open
        if (isPresenterMode || isReadOnly || isModalOpen) return;

        const rect = e.currentTarget.getBoundingClientRect();
        const x = ((e.clientX - rect.left) / rect.width) * 100;
        const y = ((e.clientY - rect.top) / rect.height) * 100;

        // ピン作成後にTagSelectorを開くことを示すフラグをセット
        setAwaitingTagSelection(true);
        await pinSlide(currentSlide, x, y);
    };

    const handlePinClick = (pinId: string) => {
        if (isPresenterMode || isReadOnly || isModalOpen) return;
        setSelectedPinId(pinId);
        setShowTagSelector(true);
    };

    const handleHeatmapClick = async (e: React.MouseEvent, x: number, y: number) => {
        e.stopPropagation();
        if (isPresenterMode || isReadOnly || isModalOpen) return;

        // 自分の気になるマークを探す（pinsは自分のピンのみ保持）
        const myAttentionMark = pins.find(p =>
            p.slideNumber === currentSlide &&
            p.type === 'attention' &&
            Math.abs(p.x - x) < 5 &&
            Math.abs(p.y - y) < 5
        );

        if (myAttentionMark) {
            // 自分のマーク → 質問に変換
            await convertAttentionToQuestion(myAttentionMark.id);
        } else {
            // 他人のマーク → 新しいピンを作成
            setAwaitingTagSelection(true);
            await pinSlide(currentSlide, x, y);
        }
    };

    const handleImageLoad = () => {
        setImageLoading(false);
        setImageError(false);
    };

    const handleImageError = () => {
        setImageLoading(false);
        setImageError(true);
    };

    // 興味ヒートマップポイントをクリック
    const handleInterestHeatmapClick = async (e: React.MouseEvent, x: number, y: number) => {
        e.stopPropagation();
        if (isReadOnly || isModalOpen) return;

        // 付近のピン/質問を取得してポップオーバーを表示
        setHeatmapPopoverPosition({
            x,
            y,
            screenX: e.clientX,
            screenY: e.clientY,
        });
        setShowHeatmapPopover(true);
        await getNearbyItems(currentSlide, x, y);
    };

    // キーボードショートカット（H キー）でトグル
    const handleKeyDown = useCallback((e: KeyboardEvent) => {
        // 入力フィールドにフォーカスがある場合は無視
        if (e.target instanceof HTMLInputElement || e.target instanceof HTMLTextAreaElement) {
            return;
        }
        if (e.key === 'h' || e.key === 'H') {
            toggleInterestHeatmap();
        }
    }, [toggleInterestHeatmap]);

    useEffect(() => {
        window.addEventListener('keydown', handleKeyDown);
        return () => {
            window.removeEventListener('keydown', handleKeyDown);
        };
    }, [handleKeyDown]);

    return (
        <div
            ref={containerRef}
            className="slide-container"
            style={{ aspectRatio: `${slideAspectRatio}`, cursor: isReadOnly ? 'default' : undefined }}
            onClick={(isPresenterMode || isReadOnly) ? undefined : handleSlideClick}
        >
            {/* Slide content */}
            {slideImageUrl && !imageError ? (
                <div className="slide-image-wrapper">
                    {imageLoading && (
                        <div className="slide-loading">
                            <div className="spinner"></div>
                            <span>スライドを読み込み中...</span>
                        </div>
                    )}
                    <img
                        key={slideImageUrl}
                        src={slideImageUrl}
                        alt={`スライド ${currentSlide}`}
                        className="slide-image"
                        onLoad={handleImageLoad}
                        onError={handleImageError}
                        style={{ display: imageLoading ? 'none' : 'block' }}
                    />
                </div>
            ) : (
                <div className="slide-placeholder">
                    <h2>スライド {currentSlide}</h2>
                    <div className="slide-content-mock">
                        {imageError ? (
                            <div className="slide-error">
                                スライドを読み込めませんでした
                            </div>
                        ) : totalSlides === 0 ? (
                            <div className="slide-no-content">
                                スライドがアップロードされていません
                            </div>
                        ) : (
                            <>
                                <div style={{ fontSize: '1.5rem', fontWeight: 600, marginBottom: '1rem' }}>
                                    プレゼンテーション
                                </div>
                                <div className="chart-mock"></div>
                                <div style={{ fontSize: '0.9rem', lineHeight: '1.6' }}>
                                    スライドコンテンツがここに表示されます
                                </div>
                            </>
                        )}
                    </div>
                </div>
            )}

            {/* Region editor in presenter mode (regions only visible here) */}
            {isPresenterMode && <RegionEditor containerRef={containerRef} />}

            {/* 興味ヒートマップトグルボタン */}
            {!isReadOnly && (
                <button
                    className={`interest-heatmap-toggle ${showInterestHeatmap ? 'active' : ''}`}
                    onClick={(e) => {
                        e.stopPropagation();
                        toggleInterestHeatmap();
                    }}
                    title={showInterestHeatmap ? '興味ヒートマップを非表示 (H)' : '興味ヒートマップを表示 (H)'}
                >
                    <svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2">
                        {showInterestHeatmap ? (
                            <>
                                <path d="M1 12s4-8 11-8 11 8 11 8-4 8-11 8-11-8-11-8z" />
                                <circle cx="12" cy="12" r="3" />
                            </>
                        ) : (
                            <>
                                <path d="M17.94 17.94A10.07 10.07 0 0 1 12 20c-7 0-11-8-11-8a18.45 18.45 0 0 1 5.06-5.94M9.9 4.24A9.12 9.12 0 0 1 12 4c7 0 11 8 11 8a18.5 18.5 0 0 1-2.16 3.19m-6.72-1.07a3 3 0 1 1-4.24-4.24" />
                                <line x1="1" y1="1" x2="23" y2="23" />
                            </>
                        )}
                    </svg>
                </button>
            )}

            {/* 興味ヒートマップ（他ユーザーのピン・質問位置） */}
            {showInterestHeatmap && currentInterestHeatmap.map((point, index) => (
                <div
                    key={`interest-${index}`}
                    className="interest-heatmap-point clickable"
                    style={{
                        left: `${point.x}%`,
                        top: `${point.y}%`,
                        opacity: point.intensity,
                    }}
                    onClick={(e) => handleInterestHeatmapClick(e, point.x, point.y)}
                />
            ))}

            {/* ヒートマップポップオーバー */}
            <HeatmapPopover />

            {/* ヒートマップ（気になるマーク） - 色の濃さで人数を表現 */}
            {currentHeatmap.map((point, index) => (
                <div
                    key={`heatmap-${index}`}
                    className="heatmap-point"
                    style={{
                        left: `${point.x}%`,
                        top: `${point.y}%`,
                        opacity: point.intensity,
                    }}
                    onClick={(e) => handleHeatmapClick(e, point.x, point.y)}
                />
            ))}

            {/* Pins (only in audience mode) */}
            {!isPresenterMode && currentPins.map(pin => (
                <PinMarker
                    key={pin.id}
                    pin={pin}
                    onClick={() => handlePinClick(pin.id)}
                />
            ))}

            {/* Question highlight marker */}
            {showQuestionHighlight && selectedQuestion && (
                <div
                    className="question-highlight"
                    style={{
                        left: `${selectedQuestion.x}%`,
                        top: `${selectedQuestion.y}%`,
                    }}
                >
                    <div className="question-highlight-pulse" />
                    <div className="question-highlight-label">
                        {selectedQuestion.content.slice(0, 20)}...
                    </div>
                </div>
            )}
        </div>
    );
};
