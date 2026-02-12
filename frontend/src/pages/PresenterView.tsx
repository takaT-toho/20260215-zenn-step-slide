import { useEffect, useState } from 'react';
import { useSearchParams, useNavigate } from 'react-router-dom';
import { SlideViewer } from '../components/SlideViewer';
import { SlideNavigation } from '../components/SlideNavigation';
import { QuestionList } from '../components/QuestionList';
import { useAppStore } from '../store/useAppStore';
import { useSignalR } from '../hooks/useSignalR';

const API_URL = import.meta.env.VITE_API_URL || 'http://localhost:5000';

const DEFAULT_TAGS = [
  { id: 1, code: 'unclear', nameJa: 'わからない', nameEn: 'Unclear', descriptionJa: '説明が不十分だった', descriptionEn: 'Insufficient explanation' },
  { id: 2, code: 'evidence', nameJa: '本当？', nameEn: 'Evidence?', descriptionJa: '根拠や出典が気になる', descriptionEn: 'Want evidence or source' },
  { id: 3, code: 'example', nameJa: '例えば？', nameEn: 'Example?', descriptionJa: '具体例がほしい', descriptionEn: 'Want concrete example' },
  { id: 4, code: 'why', nameJa: 'なぜ？', nameEn: 'Why?', descriptionJa: '理由や背景を知りたい', descriptionEn: 'Want to know reason' },
  { id: 5, code: 'impact', nameJa: 'それで？', nameEn: 'Impact?', descriptionJa: '次のアクションや影響を知りたい', descriptionEn: 'Want to know impact' },
  { id: 6, code: 'others', nameJa: '他の人は？', nameEn: 'Others?', descriptionJa: '異なる見解があるか知りたい', descriptionEn: 'Want to know different views' },
];

export function PresenterView() {
  const [searchParams] = useSearchParams();
  const navigate = useNavigate();
  const { setAvailableTags, setSessionId, setSlideSetId, setUserId, setRegions, setPresenterMode, isSessionActive, setSessionActive } = useAppStore();
  useSignalR(); // SignalR接続を確立し、リアルタイムイベントを受信

  const sessionId = searchParams.get('session');
  const token = searchParams.get('token');

  const [isValidating, setIsValidating] = useState(true);
  const [isValid, setIsValid] = useState(false);
  const [isEndingSession, setIsEndingSession] = useState(false);

  useEffect(() => {
    if (!sessionId || !token) {
      navigate('/');
      return;
    }

    // Validate presenter token
    const validateToken = async () => {
      try {
        const response = await fetch(`${API_URL}/api/sessions/${sessionId}/validate?token=${encodeURIComponent(token)}`);
        if (response.ok) {
          const data = await response.json();
          if (data.isValid) {
            setIsValid(true);
            initializeSession();
          } else {
            // Invalid token - redirect to audience view
            navigate(`/audience?session=${sessionId}`);
          }
        } else {
          navigate('/');
        }
      } catch (error) {
        console.error('Token validation failed:', error);
        navigate('/');
      } finally {
        setIsValidating(false);
      }
    };

    const initializeSession = async () => {
      setPresenterMode(true);
      setAvailableTags(DEFAULT_TAGS);
      setSessionId(sessionId);

      // Generate user ID if not exists
      let uid = localStorage.getItem('stepwise_uid');
      if (!uid) {
        uid = crypto.randomUUID();
        localStorage.setItem('stepwise_uid', uid);
      }
      setUserId(uid);

      // Fetch session details to get SlideSetId and active status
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

    validateToken();
  }, [sessionId, token, navigate, setAvailableTags, setSessionId, setSlideSetId, setUserId, setRegions, setPresenterMode]);

  const handleEndSession = async () => {
    if (!confirm('セッションを終了しますか？聴衆は新しいピンや質問を追加できなくなります。')) {
      return;
    }

    setIsEndingSession(true);
    try {
      const res = await fetch(`${API_URL}/api/sessions/${sessionId}/end?token=${encodeURIComponent(token!)}`, {
        method: 'POST',
      });
      if (res.ok) {
        setSessionActive(false);
      } else {
        alert('セッション終了に失敗しました');
      }
    } catch (error) {
      console.error('Failed to end session:', error);
      alert('セッション終了に失敗しました');
    } finally {
      setIsEndingSession(false);
    }
  };

  const handleRestartSession = async () => {
    if (!confirm('セッションを再開しますか？')) {
      return;
    }

    setIsEndingSession(true);
    try {
      const res = await fetch(`${API_URL}/api/sessions/${sessionId}/restart?token=${encodeURIComponent(token!)}`, {
        method: 'POST',
      });
      if (res.ok) {
        setSessionActive(true);
      } else {
        alert('セッション再開に失敗しました');
      }
    } catch (error) {
      console.error('Failed to restart session:', error);
      alert('セッション再開に失敗しました');
    } finally {
      setIsEndingSession(false);
    }
  };

  if (isValidating) {
    return (
      <div className="app-container">
        <div className="loading-container">
          <p>認証中...</p>
        </div>
      </div>
    );
  }

  if (!isValid) {
    return null;
  }

  return (
    <div className="app-container">
      <header className="app-header">
        <h1>Stepwise Interaction</h1>
        <div style={{ display: 'flex', alignItems: 'center', gap: '1rem' }}>
          <span className="mode-badge presenter">発表者モード</span>
          {isSessionActive ? (
            <button
              onClick={handleEndSession}
              disabled={isEndingSession}
              style={{
                padding: '0.5rem 1rem',
                background: 'rgba(239, 68, 68, 0.2)',
                border: '1px solid rgba(239, 68, 68, 0.5)',
                borderRadius: '8px',
                color: '#ef4444',
                cursor: 'pointer',
                fontSize: '0.85rem',
              }}
            >
              {isEndingSession ? '処理中...' : 'セッション終了'}
            </button>
          ) : (
            <button
              onClick={handleRestartSession}
              disabled={isEndingSession}
              style={{
                padding: '0.5rem 1rem',
                background: 'rgba(34, 197, 94, 0.2)',
                border: '1px solid rgba(34, 197, 94, 0.5)',
                borderRadius: '8px',
                color: '#22c55e',
                cursor: 'pointer',
                fontSize: '0.85rem',
              }}
            >
              {isEndingSession ? '処理中...' : 'セッション再開'}
            </button>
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
          このセッションは終了しています。聴衆は閲覧のみ可能です。
        </div>
      )}

      <main className="content-area">
        <SlideViewer />
        <SlideNavigation />
      </main>

      {/* Question List for presenter */}
      <QuestionList presenterToken={token || undefined} />
    </div>
  );
}
