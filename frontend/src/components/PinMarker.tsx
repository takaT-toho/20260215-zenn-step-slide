import React from 'react';
import type { Pin } from '../types';

interface PinMarkerProps {
    pin: Pin;
    onClick: () => void;
}

export const PinMarker: React.FC<PinMarkerProps> = ({ pin, onClick }) => {
    const hasTag = pin.tags && pin.tags.length > 0;

    return (
        <div
            className={`pin-marker ${hasTag ? 'has-tag' : ''}`}
            onClick={(e) => {
                e.stopPropagation();
                onClick();
            }}
            style={{
                left: `${pin.x}%`,
                top: `${pin.y}%`,
            }}
            title={hasTag ? "タグ付き" : "未タグ"}
        >
            {/* Inner dot or effect can be added here via CSS */}
        </div>
    );
};
