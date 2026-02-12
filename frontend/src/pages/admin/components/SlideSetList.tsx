import { useState, useEffect } from 'react';
import { Link } from 'react-router-dom';
import type { SlideSet } from '../../../types';

const API_BASE = import.meta.env.VITE_API_URL || 'http://localhost:5000';

export function SlideSetList() {
  const [slideSets, setSlideSets] = useState<SlideSet[]>([]);
  const [isLoading, setIsLoading] = useState(true);
  const [error, setError] = useState('');

  useEffect(() => {
    const fetchSlideSets = async () => {
      try {
        const res = await fetch(`${API_BASE}/api/slidesets`);
        if (!res.ok) throw new Error('Failed to load slide sets');
        const data = await res.json();
        setSlideSets(data);
      } catch (err) {
        setError(err instanceof Error ? err.message : 'An error occurred');
      } finally {
        setIsLoading(false);
      }
    };
    fetchSlideSets();
  }, []);

  if (isLoading) return <div className="loading-container">Loading...</div>;
  if (error) return <div className="error-message">{error}</div>;

  if (slideSets.length === 0) {
    return (
      <div className="empty-state">
        <h3>No Slide Sets</h3>
        <p>Create your first slide set to get started.</p>
        <Link to="/admin/slidesets/new" className="btn btn-primary">
          Create Slide Set
        </Link>
      </div>
    );
  }

  return (
    <div className="item-list">
      {slideSets.map((slideSet) => (
        <Link
          key={slideSet.id}
          to={`/admin/slidesets/${slideSet.id}`}
          className="item-card"
        >
          <div className="item-card-header">
            <h3 className="item-card-title">{slideSet.name}</h3>
            <span className="item-card-badge slides">
              {slideSet.totalSlides} slides
            </span>
          </div>
          {slideSet.description && (
            <p className="item-card-description">{slideSet.description}</p>
          )}
          <div className="item-card-meta">
            <span>
              Created {new Date(slideSet.createdAt).toLocaleDateString()}
            </span>
            {slideSet.activeSessionCount !== undefined && slideSet.activeSessionCount > 0 && (
              <span>{slideSet.activeSessionCount} active sessions</span>
            )}
          </div>
        </Link>
      ))}
    </div>
  );
}
