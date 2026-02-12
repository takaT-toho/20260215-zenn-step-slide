import { useState, useEffect } from 'react';
import { Link } from 'react-router-dom';
import type { SessionSummary } from '../../../types';

const API_BASE = import.meta.env.VITE_API_URL || 'http://localhost:5000';

export function SessionList() {
  const [sessions, setSessions] = useState<SessionSummary[]>([]);
  const [isLoading, setIsLoading] = useState(true);
  const [error, setError] = useState('');

  useEffect(() => {
    const fetchSessions = async () => {
      try {
        const res = await fetch(`${API_BASE}/api/sessions`);
        if (!res.ok) throw new Error('Failed to load sessions');
        const data = await res.json();
        setSessions(data);
      } catch (err) {
        setError(err instanceof Error ? err.message : 'An error occurred');
      } finally {
        setIsLoading(false);
      }
    };
    fetchSessions();
  }, []);

  if (isLoading) return <div className="loading-container">Loading...</div>;
  if (error) return <div className="error-message">{error}</div>;

  if (sessions.length === 0) {
    return (
      <div className="empty-state">
        <h3>No Sessions</h3>
        <p>Create a session to start presenting.</p>
        <Link to="/admin/sessions/new" className="btn btn-primary">
          Create Session
        </Link>
      </div>
    );
  }

  return (
    <div className="item-list">
      {sessions.map((session) => (
        <Link
          key={session.id}
          to={`/admin/sessions/${session.id}`}
          className="item-card"
        >
          <div className="item-card-header">
            <h3 className="item-card-title">{session.title}</h3>
            <span className={`item-card-badge ${session.isActive ? 'active' : 'inactive'}`}>
              {session.isActive ? 'Active' : 'Ended'}
            </span>
          </div>
          {session.description && (
            <p className="item-card-description">{session.description}</p>
          )}
          <div className="item-card-meta">
            <span>
              Created {new Date(session.createdAt).toLocaleDateString()}
            </span>
            {session.slideSetName && <span>{session.slideSetName}</span>}
            <span>{session.totalSlides} slides</span>
          </div>
        </Link>
      ))}
    </div>
  );
}
