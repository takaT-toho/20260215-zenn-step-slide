import { useState, useEffect } from 'react';
import { useNavigate, useSearchParams } from 'react-router-dom';
import type { SlideSet } from '../../types';

const API_BASE = import.meta.env.VITE_API_URL || 'http://localhost:5000';

export function SessionCreate() {
  const navigate = useNavigate();
  const [searchParams] = useSearchParams();
  const preSelectedSlideSetId = searchParams.get('slideSetId');

  const [title, setTitle] = useState('');
  const [description, setDescription] = useState('');
  const [slideSetId, setSlideSetId] = useState(preSelectedSlideSetId || '');
  const [slideSets, setSlideSets] = useState<SlideSet[]>([]);
  const [isLoading, setIsLoading] = useState(false);
  const [error, setError] = useState('');

  useEffect(() => {
    const fetchSlideSets = async () => {
      try {
        const res = await fetch(`${API_BASE}/api/slidesets`);
        if (!res.ok) throw new Error('Failed to load slide sets');
        const data = await res.json();
        setSlideSets(data);
      } catch (err) {
        console.error('Failed to load slide sets:', err);
      }
    };
    fetchSlideSets();
  }, []);

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!title.trim()) {
      setError('Title is required');
      return;
    }

    setIsLoading(true);
    setError('');

    try {
      const res = await fetch(`${API_BASE}/api/sessions`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({
          title: title.trim(),
          description: description.trim() || null,
          slideSetId: slideSetId || null,
        }),
      });

      if (!res.ok) throw new Error('Failed to create session');

      const session = await res.json();

      // Save presenter token to localStorage for later access
      localStorage.setItem(`stepwise_presenter_token_${session.id}`, session.presenterToken);

      navigate(`/admin/sessions/${session.id}?token=${session.presenterToken}`);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'An error occurred');
    } finally {
      setIsLoading(false);
    }
  };

  return (
    <div className="admin-form-container">
      <div className="admin-form-card">
        <h2>Create Session</h2>

        {error && <div className="error-message">{error}</div>}

        <form onSubmit={handleSubmit}>
          <div className="admin-form-group">
            <label htmlFor="title">Title *</label>
            <input
              id="title"
              type="text"
              value={title}
              onChange={(e) => setTitle(e.target.value)}
              placeholder="Enter session title"
              disabled={isLoading}
            />
          </div>

          <div className="admin-form-group">
            <label htmlFor="description">Description</label>
            <textarea
              id="description"
              value={description}
              onChange={(e) => setDescription(e.target.value)}
              placeholder="Optional description"
              rows={3}
              disabled={isLoading}
            />
          </div>

          <div className="admin-form-group">
            <label htmlFor="slideSet">Slide Set</label>
            <select
              id="slideSet"
              value={slideSetId}
              onChange={(e) => setSlideSetId(e.target.value)}
              disabled={isLoading}
            >
              <option value="">No slide set (legacy mode)</option>
              {slideSets.map((ss) => (
                <option key={ss.id} value={ss.id}>
                  {ss.name} ({ss.totalSlides} slides)
                </option>
              ))}
            </select>
          </div>

          <div className="admin-form-actions">
            <button
              type="button"
              className="btn btn-secondary"
              onClick={() => navigate('/admin')}
              disabled={isLoading}
            >
              Cancel
            </button>
            <button type="submit" className="btn btn-primary" disabled={isLoading}>
              {isLoading ? 'Creating...' : 'Create Session'}
            </button>
          </div>
        </form>
      </div>
    </div>
  );
}
