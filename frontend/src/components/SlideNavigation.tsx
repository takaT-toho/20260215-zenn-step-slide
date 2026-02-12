import React, { useEffect, useCallback } from 'react';
import { useAppStore } from '../store/useAppStore';
import { useSignalR } from '../hooks/useSignalR';

export const SlideNavigation: React.FC = () => {
    const { currentSlide, totalSlides, setCurrentSlide, isPresenterMode } = useAppStore();
    const { changeSlide } = useSignalR();

    const canGoPrevious = currentSlide > 1;
    const canGoNext = currentSlide < totalSlides;

    const goToPrevious = useCallback(() => {
        if (canGoPrevious) {
            const newSlide = currentSlide - 1;
            setCurrentSlide(newSlide);
            if (isPresenterMode) {
                changeSlide(newSlide);
            }
        }
    }, [canGoPrevious, currentSlide, setCurrentSlide, isPresenterMode, changeSlide]);

    const goToNext = useCallback(() => {
        if (canGoNext) {
            const newSlide = currentSlide + 1;
            setCurrentSlide(newSlide);
            if (isPresenterMode) {
                changeSlide(newSlide);
            }
        }
    }, [canGoNext, currentSlide, setCurrentSlide, isPresenterMode, changeSlide]);

    // Keyboard navigation
    useEffect(() => {
        const handleKeyDown = (e: KeyboardEvent) => {
            // Don't trigger when typing in input fields
            if (e.target instanceof HTMLInputElement || e.target instanceof HTMLTextAreaElement) {
                return;
            }

            if (e.key === 'ArrowLeft' || e.key === 'PageUp') {
                e.preventDefault();
                goToPrevious();
            } else if (e.key === 'ArrowRight' || e.key === 'PageDown' || e.key === ' ') {
                e.preventDefault();
                goToNext();
            }
        };

        window.addEventListener('keydown', handleKeyDown);
        return () => window.removeEventListener('keydown', handleKeyDown);
    }, [goToPrevious, goToNext]);

    if (totalSlides <= 0) {
        return null;
    }

    return (
        <div className="slide-navigation">
            <button
                className="nav-button prev"
                onClick={goToPrevious}
                disabled={!canGoPrevious}
                aria-label="前のスライド"
            >
                <svg viewBox="0 0 24 24" width="24" height="24">
                    <path fill="currentColor" d="M15.41 7.41L14 6l-6 6 6 6 1.41-1.41L10.83 12z" />
                </svg>
            </button>

            <span className="slide-indicator">
                {currentSlide} / {totalSlides}
            </span>

            <button
                className="nav-button next"
                onClick={goToNext}
                disabled={!canGoNext}
                aria-label="次のスライド"
            >
                <svg viewBox="0 0 24 24" width="24" height="24">
                    <path fill="currentColor" d="M10 6L8.59 7.41 13.17 12l-4.58 4.59L10 18l6-6z" />
                </svg>
            </button>
        </div>
    );
};
