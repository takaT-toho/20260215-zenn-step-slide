import type { Region } from '../types';

/**
 * 指定座標が属するリージョンを特定する。
 * 複数のリージョンに属する場合は面積最小のものを返す（より具体的な領域）。
 */
export function findRegionAtPoint(
    regions: Region[],
    slideNumber: number,
    x: number,
    y: number
): Region | undefined {
    const candidates = regions.filter(r =>
        r.slideNumber === slideNumber &&
        r.x1 <= x && x <= r.x2 &&
        r.y1 <= y && y <= r.y2
    );

    if (candidates.length === 0) return undefined;

    return candidates.reduce((smallest, r) => {
        const area = (r.x2 - r.x1) * (r.y2 - r.y1);
        const smallestArea = (smallest.x2 - smallest.x1) * (smallest.y2 - smallest.y1);
        return area < smallestArea ? r : smallest;
    });
}
