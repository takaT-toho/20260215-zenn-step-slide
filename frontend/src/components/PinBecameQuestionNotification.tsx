import React, { useEffect } from 'react';
import { useAppStore } from '../store/useAppStore';

export const PinBecameQuestionNotification: React.FC = () => {
    const { pinBecameQuestionNotification, setPinBecameQuestionNotification } = useAppStore();

    // 10秒後に自動消去
    useEffect(() => {
        if (!pinBecameQuestionNotification) return;
        const timer = setTimeout(() => setPinBecameQuestionNotification(null), 10000);
        return () => clearTimeout(timer);
    }, [pinBecameQuestionNotification, setPinBecameQuestionNotification]);

    if (!pinBecameQuestionNotification) return null;

    return (
        <div className="pin-question-toast">
            <div className="toast-icon">❓</div>
            <div className="toast-content">
                <div className="toast-title">ピンが質問になりました！</div>
                <div className="toast-message">{pinBecameQuestionNotification.message}</div>
                <div className="toast-detail">
                    {pinBecameQuestionNotification.content.length > 50
                        ? pinBecameQuestionNotification.content.slice(0, 50) + '...'
                        : pinBecameQuestionNotification.content}
                </div>
            </div>
            <button className="toast-close" onClick={() => setPinBecameQuestionNotification(null)}>
                ×
            </button>
        </div>
    );
};
