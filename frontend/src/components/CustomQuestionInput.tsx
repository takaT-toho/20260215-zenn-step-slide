import React, { useState } from 'react';
import { useAppStore } from '../store/useAppStore';
import { useSignalR } from '../hooks/useSignalR';

export const CustomQuestionInput: React.FC = () => {
    const {
        showCustomQuestionInput,
        setShowCustomQuestionInput,
        pendingPinPosition,
        setPendingPinPosition,
        currentSlide,
    } = useAppStore();
    const { createCustomQuestion } = useSignalR();
    const [content, setContent] = useState('');
    const [isSubmitting, setIsSubmitting] = useState(false);

    if (!showCustomQuestionInput || !pendingPinPosition) return null;

    const handleSubmit = async () => {
        if (!content.trim()) return;

        setIsSubmitting(true);
        try {
            await createCustomQuestion(
                currentSlide,
                pendingPinPosition.x,
                pendingPinPosition.y,
                content.trim()
            );
            setContent('');
            setShowCustomQuestionInput(false);
            setPendingPinPosition(null);
        } catch (error) {
            console.error('Failed to submit custom question:', error);
        } finally {
            setIsSubmitting(false);
        }
    };

    const handleClose = () => {
        setContent('');
        setShowCustomQuestionInput(false);
        setPendingPinPosition(null);
    };

    return (
        <div className="overlay-backdrop">
            <div className="glass-modal">
                <h3 style={{ marginTop: 0, marginBottom: '0.5rem' }}>質問を入力</h3>
                <p style={{ color: '#94a3b8', fontSize: '0.9rem', marginBottom: '1rem' }}>
                    スライド {currentSlide} に対する質問を入力してください
                </p>

                <textarea
                    className="glass-input"
                    style={{
                        width: '100%',
                        minHeight: '120px',
                        resize: 'vertical',
                        marginBottom: '1rem',
                        boxSizing: 'border-box',
                    }}
                    placeholder="質問内容を入力..."
                    value={content}
                    onChange={(e) => setContent(e.target.value)}
                    autoFocus
                />

                <div style={{ display: 'flex', gap: '0.5rem' }}>
                    <button
                        className="btn btn-secondary"
                        style={{ flex: 1 }}
                        onClick={handleClose}
                        disabled={isSubmitting}
                    >
                        キャンセル
                    </button>
                    <button
                        className="btn btn-primary"
                        style={{ flex: 1 }}
                        onClick={handleSubmit}
                        disabled={!content.trim() || isSubmitting}
                    >
                        {isSubmitting ? '投稿中...' : '質問を投稿'}
                    </button>
                </div>
            </div>
        </div>
    );
};
