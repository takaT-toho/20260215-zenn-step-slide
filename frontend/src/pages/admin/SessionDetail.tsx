import { useState, useEffect, useCallback } from 'react';
import { useParams, useNavigate, useSearchParams, Link } from 'react-router-dom';
import { QRCodeDisplay } from '../../components/QRCodeDisplay';
import type { SessionDetail as SessionDetailType } from '../../types';

const API_BASE = import.meta.env.VITE_API_URL || 'http://localhost:5000';

export function SessionDetail() {
  const { id } = useParams<{ id: string }>();
  const [searchParams] = useSearchParams();
  const navigate = useNavigate();
  const [session, setSession] = useState<SessionDetailType | null>(null);
  const [isLoading, setIsLoading] = useState(true);
  const [error, setError] = useState('');

  // Get presenter token from URL or localStorage
  const urlToken = searchParams.get('token');
  const storedToken = id ? localStorage.getItem(`stepwise_presenter_token_${id}`) : null;
  const presenterToken = urlToken || storedToken;

  // If token is in URL but not in localStorage, save it
  useEffect(() => {
    if (urlToken && id) {
      localStorage.setItem(`stepwise_presenter_token_${id}`, urlToken);
    }
  }, [urlToken, id]);

  const fetchSession = useCallback(async () => {
    try {
      const res = await fetch(`${API_BASE}/api/sessions/${id}`);
      if (!res.ok) throw new Error('Failed to load session');
      const data = await res.json();
      setSession(data);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'An error occurred');
    } finally {
      setIsLoading(false);
    }
  }, [id]);

  useEffect(() => {
    fetchSession();
  }, [fetchSession]);

  const handleDelete = async () => {
    if (!presenterToken) {
      setError('Presenter token required to delete session');
      return;
    }

    if (!confirm('Are you sure you want to delete this session? This cannot be undone.')) {
      return;
    }

    try {
      const res = await fetch(`${API_BASE}/api/sessions/${id}?token=${presenterToken}`, {
        method: 'DELETE',
      });
      if (!res.ok) throw new Error('Failed to delete session');
      navigate('/admin');
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to delete');
    }
  };

  const handleEndSession = async () => {
    if (!presenterToken) {
      setError('Presenter token required to end session');
      return;
    }

    if (!confirm('セッションを終了しますか？聴衆は新しいピンや質問を追加できなくなります。')) {
      return;
    }

    try {
      const res = await fetch(`${API_BASE}/api/sessions/${id}/end?token=${presenterToken}`, {
        method: 'POST',
      });
      if (!res.ok) throw new Error('Failed to end session');
      await fetchSession();
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to end session');
    }
  };

  const handleRestartSession = async () => {
    if (!presenterToken) {
      setError('Presenter token required to restart session');
      return;
    }

    if (!confirm('セッションを再開しますか？')) {
      return;
    }

    try {
      const res = await fetch(`${API_BASE}/api/sessions/${id}/restart?token=${presenterToken}`, {
        method: 'POST',
      });
      if (!res.ok) throw new Error('Failed to restart session');
      await fetchSession();
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to restart session');
    }
  };

  const copyToClipboard = (text: string) => {
    navigator.clipboard.writeText(text);
  };

  const formatRelativeTime = (dateString: string) => {
    const date = new Date(dateString);
    const now = new Date();
    const diffMs = now.getTime() - date.getTime();
    const diffMinutes = Math.floor(diffMs / 60000);
    const diffHours = Math.floor(diffMinutes / 60);
    const diffDays = Math.floor(diffHours / 24);

    if (diffMinutes < 1) return 'たった今';
    if (diffMinutes < 60) return `${diffMinutes}分前`;
    if (diffHours < 24) return `${diffHours}時間前`;
    return `${diffDays}日前`;
  };

  if (isLoading) return <div className="loading-container">Loading...</div>;
  if (error) return <div className="error-message">{error}</div>;
  if (!session) return <div className="error-message">Session not found</div>;

  const baseUrl = window.location.origin;
  const presenterUrl = presenterToken
    ? `${baseUrl}/presenter?session=${id}&token=${presenterToken}`
    : '';
  const audienceUrl = `${baseUrl}/audience?session=${id}`;

  return (
    <div className="session-detail">
      <div className="session-header">
        <div className="session-info">
          <h2>{session.title}</h2>
          {session.description && <p style={{ color: '#94a3b8' }}>{session.description}</p>}
        </div>
      </div>

      {/* Session Status Control */}
      <div className="admin-form-card">
        <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', flexWrap: 'wrap', gap: '1rem' }}>
          <div>
            <div className="session-status" style={{ marginBottom: '0.5rem' }}>
              <span className={`status-dot ${session.isActive ? 'active' : 'inactive'}`}></span>
              <span style={{ fontWeight: 600, fontSize: '1.1rem' }}>
                {session.isActive ? 'Active' : 'Ended'}
              </span>
            </div>
            <p style={{ margin: 0, color: '#94a3b8', fontSize: '0.85rem' }}>
              {session.isActive
                ? `最終アクティビティ: ${formatRelativeTime(session.lastActivityAt)}`
                : `終了日時: ${new Date(session.endedAt!).toLocaleString('ja-JP')}`
              }
            </p>
          </div>
          {presenterToken && (
            <div>
              {session.isActive ? (
                <button className="btn btn-secondary" onClick={handleEndSession} style={{ background: 'rgba(239, 68, 68, 0.2)', borderColor: 'rgba(239, 68, 68, 0.5)', color: '#ef4444' }}>
                  セッション終了
                </button>
              ) : (
                <button className="btn btn-primary" onClick={handleRestartSession}>
                  セッション再開
                </button>
              )}
            </div>
          )}
        </div>
        {!session.isActive && (
          <p style={{ margin: '1rem 0 0 0', padding: '0.75rem', background: 'rgba(239, 68, 68, 0.1)', borderRadius: '8px', color: '#f87171', fontSize: '0.85rem' }}>
            このセッションは終了しています。聴衆は閲覧のみ可能で、新しいピンや質問を追加できません。
          </p>
        )}
      </div>

      <div className="slideset-stats">
        <div className="stat-item">
          <span className="stat-value">{session.totalSlides}</span>
          <span className="stat-label">Slides</span>
        </div>
        <div className="stat-item">
          <span className="stat-value">{session.currentSlide}</span>
          <span className="stat-label">Current Slide</span>
        </div>
        {session.slideSetName && (
          <div className="stat-item">
            <span className="stat-value" style={{ fontSize: '1rem' }}>{session.slideSetName}</span>
            <span className="stat-label">Slide Set</span>
          </div>
        )}
      </div>

      {/* Analytics Link */}
      <div className="admin-form-card" style={{ textAlign: 'center' }}>
        <Link to={`/admin/sessions/${id}/analytics`} className="btn btn-primary" style={{ display: 'inline-flex', alignItems: 'center', gap: '0.5rem' }}>
          <span>📊</span>
          <span>セッション分析を見る</span>
        </Link>
        <p style={{ margin: '0.75rem 0 0 0', color: '#94a3b8', fontSize: '0.85rem' }}>
          質問、ピン、ヒートマップなどの詳細な分析を確認できます
        </p>
      </div>

      {/* QR Code for Audience */}
      <QRCodeDisplay url={audienceUrl} title="Audience URL" />

      {/* URLs */}
      <div className="admin-form-card">
        <h3 style={{ margin: '0 0 1rem 0', fontSize: '1rem', color: '#94a3b8' }}>Session URLs</h3>

        <div className="url-group">
          <label>Audience URL</label>
          <div className="url-input-group">
            <input type="text" value={audienceUrl} readOnly />
            <button className="copy-btn" onClick={() => copyToClipboard(audienceUrl)}>
              Copy
            </button>
          </div>
        </div>

        {presenterUrl ? (
          <div className="url-group">
            <label>Presenter URL</label>
            <div className="url-input-group">
              <input type="text" value={presenterUrl} readOnly />
              <button className="copy-btn" onClick={() => copyToClipboard(presenterUrl)}>
                Copy
              </button>
            </div>
            <p className="url-note">Keep this URL private. It contains your presenter token.</p>
          </div>
        ) : (
          <div className="url-group">
            <label>Presenter URL</label>
            <p style={{ margin: '0.5rem 0', color: '#f59e0b', fontSize: '0.85rem' }}>
              Presenter token not available. Use the original URL from when you created this session.
            </p>
          </div>
        )}

        <div className="admin-form-actions" style={{ marginTop: '1.5rem' }}>
          {presenterUrl && (
            <a
              href={presenterUrl}
              target="_blank"
              rel="noopener noreferrer"
              className="btn btn-primary"
            >
              Open Presenter View
            </a>
          )}
          <a
            href={audienceUrl}
            target="_blank"
            rel="noopener noreferrer"
            className="btn btn-secondary"
          >
            Open Audience View
          </a>
        </div>
      </div>

      {/* Danger Zone */}
      {presenterToken ? (
        <div className="danger-zone">
          <h4>Danger Zone</h4>
          <p>Deleting this session will remove all associated pins, questions, and data.</p>
          <button className="btn btn-danger" onClick={handleDelete}>
            Delete Session
          </button>
        </div>
      ) : (
        <div className="admin-form-card" style={{ marginTop: '2rem', background: 'rgba(245, 158, 11, 0.1)', borderColor: 'rgba(245, 158, 11, 0.3)' }}>
          <h4 style={{ margin: '0 0 0.5rem 0', color: '#f59e0b' }}>Limited Access</h4>
          <p style={{ margin: 0, color: '#94a3b8', fontSize: '0.9rem' }}>
            Presenter token not found. You can view this session but cannot access the presenter URL or delete it.
            If you created this session on another device, use the original presenter URL.
          </p>
        </div>
      )}
    </div>
  );
}
