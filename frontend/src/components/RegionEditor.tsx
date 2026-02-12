import React, { useState, useRef } from 'react';
import { useAppStore } from '../store/useAppStore';
import type { Region } from '../types';

const API_URL = import.meta.env.VITE_API_URL || 'http://localhost:5000';

interface RegionEditorProps {
    containerRef: React.RefObject<HTMLDivElement | null>;
}

export const RegionEditor: React.FC<RegionEditorProps> = ({ containerRef }) => {
    const { sessionId, slideSetId, currentSlide, regions, addRegion, removeRegion } = useAppStore();
    const [isDrawing, setIsDrawing] = useState(false);
    const [startPoint, setStartPoint] = useState<{ x: number; y: number } | null>(null);
    const [currentRect, setCurrentRect] = useState<{ x1: number; y1: number; x2: number; y2: number } | null>(null);
    const [regionName, setRegionName] = useState('');
    const [showNameInput, setShowNameInput] = useState(false);
    const pendingRectRef = useRef<{ x1: number; y1: number; x2: number; y2: number } | null>(null);

    const currentSlideRegions = regions.filter(r => r.slideNumber === currentSlide);

    const getRelativePosition = (e: React.MouseEvent) => {
        if (!containerRef.current) return { x: 0, y: 0 };
        const rect = containerRef.current.getBoundingClientRect();
        const x = ((e.clientX - rect.left) / rect.width) * 100;
        const y = ((e.clientY - rect.top) / rect.height) * 100;
        return { x: Math.max(0, Math.min(100, x)), y: Math.max(0, Math.min(100, y)) };
    };

    const handleMouseDown = (e: React.MouseEvent) => {
        if (e.button !== 0) return; // Left click only
        const pos = getRelativePosition(e);
        setStartPoint(pos);
        setIsDrawing(true);
    };

    const handleMouseMove = (e: React.MouseEvent) => {
        if (!isDrawing || !startPoint) return;
        const pos = getRelativePosition(e);
        setCurrentRect({
            x1: Math.min(startPoint.x, pos.x),
            y1: Math.min(startPoint.y, pos.y),
            x2: Math.max(startPoint.x, pos.x),
            y2: Math.max(startPoint.y, pos.y),
        });
    };

    const handleMouseUp = () => {
        if (!isDrawing || !currentRect) {
            setIsDrawing(false);
            return;
        }

        // Minimum size check (at least 5% x 5%)
        if (currentRect.x2 - currentRect.x1 < 5 || currentRect.y2 - currentRect.y1 < 5) {
            setIsDrawing(false);
            setStartPoint(null);
            setCurrentRect(null);
            return;
        }

        pendingRectRef.current = currentRect;
        setShowNameInput(true);
        setIsDrawing(false);
    };

    const handleSaveRegion = async () => {
        if (!pendingRectRef.current || !regionName.trim()) return;

        // Use SlideSet API if slideSetId exists, otherwise use legacy Session API
        const apiUrl = slideSetId
            ? `${API_URL}/api/slidesets/${slideSetId}/regions`
            : `${API_URL}/api/sessions/${sessionId}/regions`;

        if (!slideSetId && !sessionId) return;

        try {
            const response = await fetch(apiUrl, {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({
                    slideNumber: currentSlide,
                    name: regionName.trim(),
                    ...pendingRectRef.current,
                }),
            });

            if (response.ok) {
                const newRegion: Region = await response.json();
                addRegion(newRegion);
            }
        } catch (error) {
            console.error('Failed to create region:', error);
        }

        setShowNameInput(false);
        setRegionName('');
        setStartPoint(null);
        setCurrentRect(null);
        pendingRectRef.current = null;
    };

    const handleDeleteRegion = async (regionId: string) => {
        // Use SlideSet API if slideSetId exists, otherwise use legacy Session API
        const apiUrl = slideSetId
            ? `${API_URL}/api/slidesets/${slideSetId}/regions/${regionId}`
            : `${API_URL}/api/sessions/${sessionId}/regions/${regionId}`;

        if (!slideSetId && !sessionId) return;

        try {
            const response = await fetch(apiUrl, {
                method: 'DELETE',
            });

            if (response.ok) {
                removeRegion(regionId);
            }
        } catch (error) {
            console.error('Failed to delete region:', error);
        }
    };

    const handleCancel = () => {
        setShowNameInput(false);
        setRegionName('');
        setStartPoint(null);
        setCurrentRect(null);
        pendingRectRef.current = null;
    };

    return (
        <>
            {/* Drawing overlay */}
            <div
                className="region-draw-overlay"
                onMouseDown={handleMouseDown}
                onMouseMove={handleMouseMove}
                onMouseUp={handleMouseUp}
                onMouseLeave={handleMouseUp}
            />

            {/* Current drawing rectangle */}
            {currentRect && (
                <div
                    className="region-preview"
                    style={{
                        left: `${currentRect.x1}%`,
                        top: `${currentRect.y1}%`,
                        width: `${currentRect.x2 - currentRect.x1}%`,
                        height: `${currentRect.y2 - currentRect.y1}%`,
                    }}
                />
            )}

            {/* Existing regions */}
            {currentSlideRegions.map((region) => (
                <div
                    key={region.id}
                    className="region-box"
                    style={{
                        left: `${region.x1}%`,
                        top: `${region.y1}%`,
                        width: `${region.x2 - region.x1}%`,
                        height: `${region.y2 - region.y1}%`,
                    }}
                >
                    <span className="region-label">{region.name}</span>
                    <button
                        className="region-delete-btn"
                        onClick={() => handleDeleteRegion(region.id)}
                    >
                        ×
                    </button>
                </div>
            ))}

            {/* Name input modal */}
            {showNameInput && (
                <div className="overlay-backdrop">
                    <div className="glass-modal" style={{ maxWidth: '400px' }}>
                        <h3 style={{ margin: '0 0 1rem 0' }}>領域の名前を入力</h3>
                        <input
                            type="text"
                            className="glass-input"
                            value={regionName}
                            onChange={(e) => setRegionName(e.target.value)}
                            placeholder="例: グラフ1, 表A, 重要ポイント"
                            autoFocus
                            onKeyDown={(e) => {
                                if (e.key === 'Enter') handleSaveRegion();
                                if (e.key === 'Escape') handleCancel();
                            }}
                        />
                        <div style={{ display: 'flex', gap: '1rem', marginTop: '1rem' }}>
                            <button className="btn btn-primary" onClick={handleSaveRegion}>
                                保存
                            </button>
                            <button className="btn btn-secondary" onClick={handleCancel}>
                                キャンセル
                            </button>
                        </div>
                    </div>
                </div>
            )}
        </>
    );
};
