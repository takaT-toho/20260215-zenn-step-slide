import React, { useEffect } from 'react';
import { useAppStore } from '../store/useAppStore';

export const PinRideNotification: React.FC = () => {
    const { pinRideNotification, setPinRideNotification } = useAppStore();

    // 10秒後に自動消去
    useEffect(() => {
        if (!pinRideNotification) return;
        const timer = setTimeout(() => setPinRideNotification(null), 10000);
        return () => clearTimeout(timer);
    }, [pinRideNotification, setPinRideNotification]);

    if (!pinRideNotification) return null;

    return (
        <div className="pin-ride-toast">
            <div className="toast-icon">📌</div>
            <div className="toast-content">
                <div className="toast-title">ピンに乗っかりがありました</div>
                <div className="toast-message">{pinRideNotification.message}</div>
            </div>
            <button className="toast-close" onClick={() => setPinRideNotification(null)}>
                ×
            </button>
        </div>
    );
};
