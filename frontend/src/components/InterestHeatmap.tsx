import React from 'react';
import type { AttentionHeatmapPoint } from '../types';

interface InterestHeatmapProps {
    points: AttentionHeatmapPoint[];
}

export const InterestHeatmap: React.FC<InterestHeatmapProps> = ({ points }) => {
    return (
        <>
            {points.map((point, index) => (
                <div
                    key={`interest-${index}`}
                    className="interest-heatmap-point"
                    style={{
                        left: `${point.x}%`,
                        top: `${point.y}%`,
                        opacity: point.intensity,
                    }}
                />
            ))}
        </>
    );
};
