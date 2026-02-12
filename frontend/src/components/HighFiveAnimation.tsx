import React, { useEffect, useState } from 'react';
import { useAppStore } from '../store/useAppStore';
import { findRegionAtPoint } from '../utils/regionHelper';

export const HighFiveAnimation: React.FC = () => {
    const {
        showHighFiveAnimation,
        setShowHighFiveAnimation,
        highFiveAnimationData,
        setHighFiveAnimationData,
        setShowQuestionCreation,
        setQuestionCreationContext,
        currentSlide,
        availableTags,
        regions,
    } = useAppStore();

    const [phase, setPhase] = useState<'animation' | 'prompt'>('animation');
    const [particles, setParticles] = useState<Array<{ id: number; x: number; y: number; color: string; delay: number }>>([]);

    useEffect(() => {
        if (showHighFiveAnimation) {
            setPhase('animation');
            // パーティクル生成
            const newParticles = Array.from({ length: 20 }, (_, i) => ({
                id: i,
                x: Math.random() * 100,
                y: Math.random() * 100,
                color: ['#f59e0b', '#ef4444', '#22c55e', '#3b82f6', '#a855f7', '#ec4899'][Math.floor(Math.random() * 6)],
                delay: Math.random() * 0.5,
            }));
            setParticles(newParticles);

            // 2秒後にプロンプトに切り替え
            const timer = setTimeout(() => {
                setPhase('prompt');
            }, 2000);
            return () => clearTimeout(timer);
        }
    }, [showHighFiveAnimation]);

    if (!showHighFiveAnimation || !highFiveAnimationData) return null;

    const handleSkip = () => {
        if (phase === 'animation') {
            setPhase('prompt');
        }
    };

    const handleCreateQuestion = () => {
        const tag = availableTags.find(t => t.nameJa === highFiveAnimationData.tagName);
        const slideNum = highFiveAnimationData.slideNumber || currentSlide;
        const x = highFiveAnimationData.centerX;
        const y = highFiveAnimationData.centerY;
        const matchedRegion = findRegionAtPoint(regions, slideNum, x, y);
        setQuestionCreationContext({
            slideNumber: slideNum,
            tagId: tag?.id || 1,
            tagName: highFiveAnimationData.tagName,
            x,
            y,
            regionName: matchedRegion?.name,
        });
        setShowHighFiveAnimation(false);
        setHighFiveAnimationData(null);
        setShowQuestionCreation(true);
    };

    const handleCancel = () => {
        setShowHighFiveAnimation(false);
        setHighFiveAnimationData(null);
    };

    return (
        <div className="overlay-backdrop" onClick={phase === 'animation' ? handleSkip : undefined}>
            {phase === 'animation' ? (
                <div className="high-five-animation">
                    {/* パーティクル */}
                    {particles.map(p => (
                        <div
                            key={p.id}
                            className="high-five-particle"
                            style={{
                                left: `${p.x}%`,
                                top: `${p.y}%`,
                                backgroundColor: p.color,
                                animationDelay: `${p.delay}s`,
                            }}
                        />
                    ))}
                    {/* ハイタッチ手のアニメーション */}
                    <div className="high-five-hands">
                        <div className="high-five-hand left">
                            <span style={{ fontSize: '80px' }}>🤚</span>
                        </div>
                        <div className="high-five-hand right">
                            <span style={{ fontSize: '80px', display: 'inline-block', transform: 'scaleX(-1)' }}>🤚</span>
                        </div>
                    </div>
                    <div className="high-five-text">High Five!</div>
                    <div style={{ color: '#94a3b8', fontSize: '0.85rem', marginTop: '1rem' }}>
                        タップでスキップ
                    </div>
                </div>
            ) : (
                <div className="glass-modal" style={{ maxWidth: '400px', textAlign: 'center' }}>
                    <div style={{ fontSize: '48px', marginBottom: '16px' }}>🎉</div>
                    <h3 style={{ margin: '0 0 8px 0' }}>
                        {highFiveAnimationData.isGroupJoin
                            ? `みんなとハイタッチ！（${highFiveAnimationData.groupCount}人）`
                            : 'ハイタッチ成功！'}
                    </h3>
                    <p style={{ color: '#cbd5e1', fontSize: '0.9rem', marginBottom: '24px' }}>
                        このピンを質問に変えますか？
                    </p>
                    <div style={{ display: 'flex', gap: '12px' }}>
                        <button
                            className="btn btn-primary"
                            onClick={handleCreateQuestion}
                            style={{ flex: 1 }}
                        >
                            質問にする
                        </button>
                        <button
                            className="btn btn-secondary"
                            onClick={handleCancel}
                        >
                            キャンセル
                        </button>
                    </div>
                </div>
            )}
        </div>
    );
};
