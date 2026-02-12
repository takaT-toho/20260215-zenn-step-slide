import React, { useEffect, useState } from 'react';
import { useAppStore } from '../store/useAppStore';
import { useSignalR } from '../hooks/useSignalR';

export const MatchNotification: React.FC = () => {
    const {
        showMatchNotification,
        setShowMatchNotification,
        matches,
        clearMatches,
        highFiveState,
        setHighFiveState,
    } = useAppStore();
    const { requestHighFive } = useSignalR();
    const [countdown, setCountdown] = useState<number | null>(null);

    // カウントダウンタイマー
    useEffect(() => {
        if (highFiveState?.status === 'waiting' && highFiveState.expiresAt) {
            const updateCountdown = () => {
                const remaining = Math.max(0, Math.floor((new Date(highFiveState.expiresAt).getTime() - Date.now()) / 1000));
                setCountdown(remaining);
                if (remaining <= 0) {
                    setHighFiveState({ ...highFiveState, status: 'expired' });
                }
            };
            updateCountdown();
            const interval = setInterval(updateCountdown, 1000);
            return () => clearInterval(interval);
        } else {
            setCountdown(null);
        }
    }, [highFiveState]);

    if (!showMatchNotification || matches.length === 0) return null;

    const latestMatch = matches[matches.length - 1];

    const handleHighFive = async () => {
        await requestHighFive(latestMatch.clusterId);
    };

    const handleDismiss = () => {
        setShowMatchNotification(false);
        setHighFiveState(null);
        clearMatches();
    };

    // 待機中の表示
    if (highFiveState?.status === 'waiting') {
        return (
            <div className="match-toast">
                <div style={{ fontSize: '32px', marginBottom: '16px' }}>🖐</div>
                <h4 style={{ margin: '0 0 8px 0', fontSize: '1.2rem' }}>ハイタッチ待機中...</h4>
                <p style={{ margin: '0 0 16px 0', color: '#cbd5e1', fontSize: '0.9rem' }}>
                    もう1人がハイタッチするのを待っています
                </p>
                {countdown !== null && (
                    <div style={{
                        fontSize: '2rem',
                        fontWeight: 'bold',
                        color: countdown <= 10 ? '#f87171' : '#38bdf8',
                        marginBottom: '16px',
                    }}>
                        {countdown}s
                    </div>
                )}
                <button
                    className="btn btn-secondary"
                    onClick={handleDismiss}
                >
                    キャンセル
                </button>
            </div>
        );
    }

    // 期限切れの表示
    if (highFiveState?.status === 'expired') {
        return (
            <div className="match-toast">
                <div style={{ fontSize: '32px', marginBottom: '16px' }}>⏰</div>
                <h4 style={{ margin: '0 0 8px 0', fontSize: '1.2rem' }}>時間切れ</h4>
                <p style={{ margin: '0 0 16px 0', color: '#cbd5e1', fontSize: '0.9rem' }}>
                    ハイタッチの相手が見つかりませんでした
                </p>
                <button
                    className="btn btn-secondary"
                    onClick={handleDismiss}
                >
                    閉じる
                </button>
            </div>
        );
    }

    // 通常のマッチ通知（ハイタッチボタン付き）
    return (
        <div className="match-toast">
            <div style={{ fontSize: '32px', marginBottom: '16px' }}>🎯</div>
            <h4 style={{ margin: '0 0 8px 0', fontSize: '1.2rem' }}>マッチしました！</h4>
            <p style={{ margin: '0 0 16px 0', color: '#cbd5e1', fontSize: '0.9rem' }}>
                {latestMatch.message}
            </p>
            <div className="toast-actions">
                <button
                    className="btn btn-primary"
                    onClick={handleHighFive}
                    style={{ flex: 1, background: 'linear-gradient(135deg, #f59e0b, #d97706)' }}
                >
                    🖐 ハイタッチする
                </button>
                <button
                    className="btn btn-secondary"
                    onClick={handleDismiss}
                >
                    後で
                </button>
            </div>
        </div>
    );
};
