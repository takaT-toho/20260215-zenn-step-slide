import React, { useEffect, useState } from 'react';
import { useAppStore } from '../store/useAppStore';
import { useSignalR } from '../hooks/useSignalR';

export const QuestionCreation: React.FC = () => {
    const {
        showQuestionCreation,
        setShowQuestionCreation,
        questionCandidates,
        setQuestionCandidates,
        questionCreationContext,
        setQuestionCreationContext,
    } = useAppStore();
    const { generateQuestionCandidates, createQuestionFromPin } = useSignalR();

    const [selectedCandidate, setSelectedCandidate] = useState<number | null>(null);
    const [customText, setCustomText] = useState('');
    const [isLoading, setIsLoading] = useState(false);
    const [isSubmitting, setIsSubmitting] = useState(false);

    useEffect(() => {
        if (showQuestionCreation && questionCreationContext) {
            // 画面を開いた時点でLLMに候補生成をリクエスト
            setIsLoading(true);
            setQuestionCandidates([]);
            setSelectedCandidate(null);
            setCustomText('');
            generateQuestionCandidates(
                questionCreationContext.slideNumber,
                questionCreationContext.tagId,
                questionCreationContext.regionName,
            );
        }
    }, [showQuestionCreation, questionCreationContext]);

    useEffect(() => {
        if (questionCandidates.length > 0) {
            setIsLoading(false);
        }
    }, [questionCandidates]);

    if (!showQuestionCreation || !questionCreationContext) return null;

    const handleRegenerate = async () => {
        setIsLoading(true);
        setQuestionCandidates([]);
        setSelectedCandidate(null);
        await generateQuestionCandidates(
            questionCreationContext.slideNumber,
            questionCreationContext.tagId,
            questionCreationContext.regionName,
        );
    };

    const handleSubmit = async () => {
        const content = selectedCandidate !== null
            ? questionCandidates[selectedCandidate]?.question
            : customText.trim();

        if (!content) return;

        setIsSubmitting(true);
        await createQuestionFromPin(
            questionCreationContext.slideNumber,
            questionCreationContext.x,
            questionCreationContext.y,
            content,
            questionCreationContext.tagId,
        );
        setIsSubmitting(false);
        handleClose();
    };

    const handleClose = () => {
        setShowQuestionCreation(false);
        setQuestionCandidates([]);
        setQuestionCreationContext(null);
        setSelectedCandidate(null);
        setCustomText('');
    };

    const hasContent = selectedCandidate !== null || customText.trim().length > 0;

    return (
        <div className="overlay-backdrop">
            <div className="glass-modal" style={{ maxWidth: '500px' }}>
                <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: questionCreationContext.regionName ? '0.5rem' : '1rem' }}>
                    <h3 style={{ margin: 0 }}>質問を作成する</h3>
                    <span className="tag-badge">{questionCreationContext.tagName}</span>
                </div>
                {questionCreationContext.regionName && (
                    <div style={{ color: '#94a3b8', fontSize: '0.85rem', marginBottom: '1rem' }}>
                        対象: {questionCreationContext.regionName}
                    </div>
                )}

                {/* LLM候補 */}
                <div style={{ marginBottom: '1rem' }}>
                    {isLoading ? (
                        <div style={{ textAlign: 'center', padding: '2rem', color: '#94a3b8' }}>
                            <div className="loading-spinner" style={{ margin: '0 auto 1rem' }} />
                            質問候補を生成中...
                        </div>
                    ) : (
                        <>
                            {questionCandidates.map((candidate, index) => (
                                <div
                                    key={index}
                                    className={`question-candidate-card ${selectedCandidate === index ? 'selected' : ''}`}
                                    onClick={() => {
                                        setSelectedCandidate(selectedCandidate === index ? null : index);
                                        if (selectedCandidate !== index) setCustomText('');
                                    }}
                                >
                                    <div className="candidate-radio">
                                        <div className={`radio-dot ${selectedCandidate === index ? 'active' : ''}`} />
                                    </div>
                                    <div>
                                        <div className="candidate-question">
                                            「{candidate.question}」
                                        </div>
                                        <div className="candidate-intent">
                                            {candidate.intent}
                                        </div>
                                    </div>
                                </div>
                            ))}

                            {questionCandidates.length > 0 && (
                                <button
                                    className="btn btn-sm btn-secondary"
                                    onClick={handleRegenerate}
                                    style={{ marginTop: '0.5rem' }}
                                >
                                    再生成
                                </button>
                            )}
                        </>
                    )}
                </div>

                {/* 自由記述 */}
                <div style={{ marginBottom: '1.5rem' }}>
                    <p style={{ color: '#94a3b8', fontSize: '0.85rem', margin: '0 0 0.5rem 0' }}>
                        または自分で入力:
                    </p>
                    <textarea
                        className="glass-input"
                        style={{ width: '100%', minHeight: '60px', resize: 'vertical', boxSizing: 'border-box' }}
                        value={customText}
                        onChange={(e) => {
                            setCustomText(e.target.value);
                            if (e.target.value.trim()) setSelectedCandidate(null);
                        }}
                        placeholder="質問内容を自由に入力..."
                    />
                </div>

                {/* アクションボタン */}
                <div style={{ display: 'flex', gap: '12px' }}>
                    <button
                        className="btn btn-secondary"
                        onClick={handleClose}
                        style={{ flex: 0 }}
                    >
                        キャンセル
                    </button>
                    <button
                        className="btn btn-primary"
                        onClick={handleSubmit}
                        disabled={!hasContent || isSubmitting}
                        style={{ flex: 1 }}
                    >
                        {isSubmitting ? '投稿中...' : '質問を投稿する'}
                    </button>
                </div>
            </div>
        </div>
    );
};
