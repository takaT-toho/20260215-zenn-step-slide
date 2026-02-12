import { useEffect } from 'react';
import { useSearchParams, useNavigate } from 'react-router-dom';
import { SlideViewer } from '../components/SlideViewer';
import { SlideNavigation } from '../components/SlideNavigation';
import { TagSelector } from '../components/TagSelector';
import { MatchNotification } from '../components/MatchNotification';
import { HighFiveAnimation } from '../components/HighFiveAnimation';
import { QuestionCreation } from '../components/QuestionCreation';
import { CustomQuestionInput } from '../components/CustomQuestionInput';
import { QuestionList } from '../components/QuestionList';
import { SimilarPinsNotification } from '../components/SimilarPinsNotification';
import { PinRideNotification } from '../components/PinRideNotification';
import { PinBecameQuestionNotification } from '../components/PinBecameQuestionNotification';
import { useAppStore } from '../store/useAppStore';

const API_URL = import.meta.env.VITE_API_URL || 'http://localhost:5000';

const DEFAULT_TAGS = [
  { id: 1, code: 'unclear', nameJa: 'わからない', nameEn: 'Unclear', descriptionJa: '説明が不十分だった', descriptionEn: 'Insufficient explanation' },
  { id: 2, code: 'evidence', nameJa: '本当？', nameEn: 'Evidence?', descriptionJa: '根拠や出典が気になる', descriptionEn: 'Want evidence or source' },
  { id: 3, code: 'example', nameJa: '例えば？', nameEn: 'Example?', descriptionJa: '具体例がほしい', descriptionEn: 'Want concrete example' },
  { id: 4, code: 'why', nameJa: 'なぜ？', nameEn: 'Why?', descriptionJa: '理由や背景を知りたい', descriptionEn: 'Want to know reason' },
  { id: 5, code: 'impact', nameJa: 'それで？', nameEn: 'Impact?', descriptionJa: '次のアクションや影響を知りたい', descriptionEn: 'Want to know impact' },
  { id: 6, code: 'others', nameJa: '他の人は？', nameEn: 'Others?', descriptionJa: '異なる見解があるか知りたい', descriptionEn: 'Want to know different views' },
];

export function AudienceView() {
  const [searchParams] = useSearchParams();
  const navigate = useNavigate();
  const { setAvailableTags, setSessionId, setSlideSetId, setUserId, setRegions, setPresenterMode, isSessionActive, setSessionActive, currentSlide, totalSlides, setCurrentSlide } = useAppStore();

  const sessionId = searchParams.get('session');

  useEffect(() => {
    if (!sessionId) {
      navigate('/');
      return;
    }

    // Set audience mode (not presenter)
    setPresenterMode(false);
    setAvailableTags(DEFAULT_TAGS);
    setSessionId(sessionId);

    // Generate user ID if not exists
    let uid = localStorage.getItem('stepwise_uid');
    if (!uid) {
      uid = crypto.randomUUID();
      localStorage.setItem('stepwise_uid', uid);
    }
    setUserId(uid);

    // Fetch session details and regions
    const initializeSession = async () => {
      try {
        const sessionRes = await fetch(`${API_URL}/api/sessions/${sessionId}`);
        if (sessionRes.ok) {
          const sessionData = await sessionRes.json();
          setSessionActive(sessionData.isActive);

          if (sessionData.slideSetId) {
            setSlideSetId(sessionData.slideSetId);
            // Fetch regions from SlideSet
            const regionsRes = await fetch(`${API_URL}/api/slidesets/${sessionData.slideSetId}/regions`);
            if (regionsRes.ok) {
              const regions = await regionsRes.json();
              setRegions(regions);
            }
          } else {
            // Legacy: fetch regions from session
            const regionsRes = await fetch(`${API_URL}/api/sessions/${sessionId}/regions`);
            if (regionsRes.ok) {
              const regions = await regionsRes.json();
              setRegions(regions);
            }
          }
        }
      } catch (error) {
        console.error('Failed to fetch session/regions:', error);
      }
    };
    initializeSession();
  }, [sessionId, navigate, setAvailableTags, setSessionId, setSlideSetId, setUserId, setRegions, setPresenterMode]);

  // Mobile navigation handlers
  const goToPrevious = () => {
    if (currentSlide > 1) setCurrentSlide(currentSlide - 1);
  };
  const goToNext = () => {
    if (currentSlide < totalSlides) setCurrentSlide(currentSlide + 1);
  };

  if (!sessionId) {
    return null;
  }

  return (
    <div className="app-container">
      <header className="app-header">
        <h1>Stepwise Interaction</h1>

        {/* Mobile compact header (hidden on desktop) */}
        <div className="mobile-header-nav">
          <span className="mode-badge audience">聴衆</span>
          {!isSessionActive && (
            <span className="mobile-ended-badge">終了</span>
          )}
          <div className="mobile-slide-nav">
            <button
              className="mobile-nav-btn"
              onClick={goToPrevious}
              disabled={currentSlide <= 1}
              aria-label="前のスライド"
            >
              ◀
            </button>
            <span className="mobile-slide-indicator">
              {currentSlide} / {totalSlides}
            </span>
            <button
              className="mobile-nav-btn"
              onClick={goToNext}
              disabled={currentSlide >= totalSlides}
              aria-label="次のスライド"
            >
              ▶
            </button>
          </div>
        </div>

        {/* Desktop header right (hidden on mobile) */}
        <div className="desktop-header-right">
          <span className="mode-badge audience">聴衆モード</span>
          {!isSessionActive && (
            <span style={{
              padding: '0.25rem 0.75rem',
              background: 'rgba(239, 68, 68, 0.2)',
              border: '1px solid rgba(239, 68, 68, 0.5)',
              borderRadius: '8px',
              color: '#f87171',
              fontSize: '0.8rem',
            }}>
              終了済み
            </span>
          )}
        </div>
      </header>

      {!isSessionActive && (
        <div style={{
          background: 'rgba(239, 68, 68, 0.1)',
          borderBottom: '1px solid rgba(239, 68, 68, 0.3)',
          padding: '0.75rem 1rem',
          textAlign: 'center',
          color: '#f87171',
          fontSize: '0.9rem',
        }}>
          このセッションは終了しています。スライドと質問の閲覧のみ可能です。
        </div>
      )}

      <main className="content-area">
        <SlideViewer isReadOnly={!isSessionActive} />
        <SlideNavigation />
      </main>

      {/* Question List for audience */}
      <QuestionList isReadOnly={!isSessionActive} />

      {/* Overlays - only show when session is active */}
      {isSessionActive && (
        <>
          <TagSelector />
          <MatchNotification />
          <HighFiveAnimation />
          <QuestionCreation />
          <CustomQuestionInput />
          <SimilarPinsNotification />
          <PinRideNotification />
          <PinBecameQuestionNotification />
        </>
      )}
    </div>
  );
}
