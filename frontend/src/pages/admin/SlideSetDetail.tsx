import { useState, useEffect, useRef, useCallback } from 'react';
import { useParams, useNavigate, Link } from 'react-router-dom';
import type { SlideSet, SlideSetRegion } from '../../types';
import { SlideUploadOverlay } from '../../components/SlideUploadOverlay';

const API_BASE = import.meta.env.VITE_API_URL || 'http://localhost:5000';

export function SlideSetDetail() {
  const { id } = useParams<{ id: string }>();
  const navigate = useNavigate();
  const [slideSet, setSlideSet] = useState<SlideSet | null>(null);
  const [isLoading, setIsLoading] = useState(true);
  const [error, setError] = useState('');
  const [currentSlide, setCurrentSlide] = useState(1);
  const [isDrawing, setIsDrawing] = useState(false);
  const [isEditing, setIsEditing] = useState(false);
  const [drawStart, setDrawStart] = useState<{ x: number; y: number } | null>(null);
  const [drawEnd, setDrawEnd] = useState<{ x: number; y: number } | null>(null);
  const [regionName, setRegionName] = useState('');
  const [showNameDialog, setShowNameDialog] = useState(false);
  const [pendingRegion, setPendingRegion] = useState<{ x1: number; y1: number; x2: number; y2: number } | null>(null);
  const [isUploadingSlides, setIsUploadingSlides] = useState(false);
  const [uploadFileName, setUploadFileName] = useState('');
  const slideContainerRef = useRef<HTMLDivElement>(null);

  const fetchSlideSet = useCallback(async () => {
    try {
      const res = await fetch(`${API_BASE}/api/slidesets/${id}`);
      if (!res.ok) throw new Error('Failed to load slide set');
      const data = await res.json();
      setSlideSet(data);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'An error occurred');
    } finally {
      setIsLoading(false);
    }
  }, [id]);

  useEffect(() => {
    fetchSlideSet();
  }, [fetchSlideSet]);

  const handleDelete = async () => {
    if (!confirm('Are you sure you want to delete this slide set? This cannot be undone.')) {
      return;
    }

    try {
      const res = await fetch(`${API_BASE}/api/slidesets/${id}`, { method: 'DELETE' });
      if (!res.ok) throw new Error('Failed to delete slide set');
      navigate('/admin');
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to delete');
    }
  };

  const handleUploadSlides = async (file: File) => {
    setUploadFileName(file.name);
    setIsUploadingSlides(true);
    try {
      const formData = new FormData();
      formData.append('file', file);

      const res = await fetch(`${API_BASE}/api/slidesets/${id}/slides`, {
        method: 'POST',
        body: formData,
      });

      if (!res.ok) throw new Error('Failed to upload slides');
      await fetchSlideSet();
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to upload slides');
    } finally {
      setIsUploadingSlides(false);
    }
  };

  const getRelativePosition = (e: React.MouseEvent): { x: number; y: number } | null => {
    if (!slideContainerRef.current) return null;
    const rect = slideContainerRef.current.getBoundingClientRect();
    const x = ((e.clientX - rect.left) / rect.width) * 100;
    const y = ((e.clientY - rect.top) / rect.height) * 100;
    return { x: Math.max(0, Math.min(100, x)), y: Math.max(0, Math.min(100, y)) };
  };

  const handleMouseDown = (e: React.MouseEvent) => {
    if (!isEditing) return;
    const pos = getRelativePosition(e);
    if (pos) {
      setIsDrawing(true);
      setDrawStart(pos);
      setDrawEnd(pos);
    }
  };

  const handleMouseMove = (e: React.MouseEvent) => {
    if (!isDrawing) return;
    const pos = getRelativePosition(e);
    if (pos) setDrawEnd(pos);
  };

  const handleMouseUp = () => {
    if (!isDrawing || !drawStart || !drawEnd) return;
    setIsDrawing(false);

    const x1 = Math.min(drawStart.x, drawEnd.x);
    const y1 = Math.min(drawStart.y, drawEnd.y);
    const x2 = Math.max(drawStart.x, drawEnd.x);
    const y2 = Math.max(drawStart.y, drawEnd.y);

    if (x2 - x1 > 5 && y2 - y1 > 5) {
      setPendingRegion({ x1, y1, x2, y2 });
      setShowNameDialog(true);
    }

    setDrawStart(null);
    setDrawEnd(null);
  };

  const handleCreateRegion = async () => {
    if (!pendingRegion || !regionName.trim()) return;

    try {
      const res = await fetch(`${API_BASE}/api/slidesets/${id}/regions`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({
          slideNumber: currentSlide,
          name: regionName.trim(),
          ...pendingRegion,
        }),
      });

      if (!res.ok) throw new Error('Failed to create region');
      await fetchSlideSet();
      setShowNameDialog(false);
      setRegionName('');
      setPendingRegion(null);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to create region');
    }
  };

  const handleDeleteRegion = async (regionId: string) => {
    try {
      const res = await fetch(`${API_BASE}/api/slidesets/${id}/regions/${regionId}`, {
        method: 'DELETE',
      });
      if (!res.ok) throw new Error('Failed to delete region');
      await fetchSlideSet();
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to delete region');
    }
  };

  const currentSlideRegions = slideSet?.regions?.filter((r: SlideSetRegion) => r.slideNumber === currentSlide) || [];

  if (isLoading) return <div className="loading-container">Loading...</div>;
  if (error) return <div className="error-message">{error}</div>;
  if (!slideSet) return <div className="error-message">Slide set not found</div>;

  return (
    <div className="slideset-detail">
      <SlideUploadOverlay isVisible={isUploadingSlides} fileName={uploadFileName} />
      <div className="slideset-header">
        <div className="slideset-info">
          <h2>{slideSet.name}</h2>
          {slideSet.description && <p>{slideSet.description}</p>}
        </div>
        <div className="slideset-actions">
          <Link to={`/admin/sessions/new?slideSetId=${id}`} className="btn btn-primary">
            Create Session
          </Link>
        </div>
      </div>

      <div className="slideset-stats">
        <div className="stat-item">
          <span className="stat-value">{slideSet.totalSlides}</span>
          <span className="stat-label">Slides</span>
        </div>
        <div className="stat-item">
          <span className="stat-value">{slideSet.regions?.length || 0}</span>
          <span className="stat-label">Regions</span>
        </div>
        <div className="stat-item">
          <span className="stat-value">{slideSet.activeSessionCount || 0}</span>
          <span className="stat-label">Active Sessions</span>
        </div>
      </div>

      {/* Slide Upload */}
      {slideSet.totalSlides === 0 && (
        <div className="admin-form-card">
          <h3>Upload Slides</h3>
          <div className="admin-form-group">
            <input
              type="file"
              accept=".pptx,.ppt"
              onChange={(e) => {
                const file = e.target.files?.[0];
                if (file) handleUploadSlides(file);
              }}
              className="file-input"
              disabled={isUploadingSlides}
            />
          </div>
        </div>
      )}

      {/* Slide Preview with Region Editor */}
      {slideSet.totalSlides > 0 && (
        <div className="slide-preview-container">
          <div className="region-editor-toolbar">
            <button
              className={`btn ${isEditing ? 'btn-success' : 'btn-secondary'}`}
              onClick={() => setIsEditing(!isEditing)}
            >
              {isEditing ? 'Done Editing' : 'Edit Regions'}
            </button>
            {isEditing && (
              <span style={{ color: '#94a3b8', fontSize: '0.85rem', alignSelf: 'center' }}>
                Drag to draw regions on the slide
              </span>
            )}
          </div>

          <div
            ref={slideContainerRef}
            className="slide-preview-wrapper"
            style={{ aspectRatio: slideSet.slideAspectRatio }}
            onMouseDown={handleMouseDown}
            onMouseMove={handleMouseMove}
            onMouseUp={handleMouseUp}
            onMouseLeave={() => {
              if (isDrawing) {
                setIsDrawing(false);
                setDrawStart(null);
                setDrawEnd(null);
              }
            }}
          >
            <img
              src={`${API_BASE}/api/slidesets/${id}/slides/${currentSlide}`}
              alt={`Slide ${currentSlide}`}
              className="slide-image"
              style={{ width: '100%', height: '100%', objectFit: 'contain' }}
              draggable={false}
            />

            {/* Regions */}
            {currentSlideRegions.map((region: SlideSetRegion) => (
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
                {isEditing && (
                  <button
                    className="region-delete-btn"
                    onClick={() => handleDeleteRegion(region.id)}
                  >
                    ×
                  </button>
                )}
              </div>
            ))}

            {/* Drawing Preview */}
            {isDrawing && drawStart && drawEnd && (
              <div
                className="region-preview"
                style={{
                  left: `${Math.min(drawStart.x, drawEnd.x)}%`,
                  top: `${Math.min(drawStart.y, drawEnd.y)}%`,
                  width: `${Math.abs(drawEnd.x - drawStart.x)}%`,
                  height: `${Math.abs(drawEnd.y - drawStart.y)}%`,
                }}
              />
            )}

            {isEditing && (
              <div className="region-draw-overlay" style={{ pointerEvents: 'none' }} />
            )}
          </div>

          {/* Slide Navigation */}
          <div className="slide-navigation">
            <button
              className="nav-button"
              onClick={() => setCurrentSlide((s) => Math.max(1, s - 1))}
              disabled={currentSlide <= 1}
            >
              <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2">
                <path d="M15 18l-6-6 6-6" />
              </svg>
            </button>
            <span className="slide-indicator">
              {currentSlide} / {slideSet.totalSlides}
            </span>
            <button
              className="nav-button"
              onClick={() => setCurrentSlide((s) => Math.min(slideSet.totalSlides, s + 1))}
              disabled={currentSlide >= slideSet.totalSlides}
            >
              <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2">
                <path d="M9 18l6-6-6-6" />
              </svg>
            </button>
          </div>

          {/* Speaker Notes */}
          {slideSet.speakerNotes?.[currentSlide] && (
            <div className="speaker-notes-panel">
              <div className="speaker-notes-header">Speaker Notes</div>
              <div className="speaker-notes-content">
                {slideSet.speakerNotes[currentSlide]}
              </div>
            </div>
          )}

          {/* Region List */}
          {currentSlideRegions.length > 0 && (
            <div className="region-list">
              {currentSlideRegions.map((region: SlideSetRegion) => (
                <div key={region.id} className="region-tag">
                  <span>{region.name}</span>
                  {isEditing && (
                    <button
                      className="region-tag-delete"
                      onClick={() => handleDeleteRegion(region.id)}
                    >
                      ×
                    </button>
                  )}
                </div>
              ))}
            </div>
          )}
        </div>
      )}

      {/* Region Name Dialog */}
      {showNameDialog && (
        <div className="overlay-backdrop">
          <div className="glass-modal">
            <h3>Name this region</h3>
            <div className="admin-form-group">
              <input
                type="text"
                value={regionName}
                onChange={(e) => setRegionName(e.target.value)}
                placeholder="Region name"
                autoFocus
              />
            </div>
            <div className="admin-form-actions">
              <button
                className="btn btn-secondary"
                onClick={() => {
                  setShowNameDialog(false);
                  setRegionName('');
                  setPendingRegion(null);
                }}
              >
                Cancel
              </button>
              <button
                className="btn btn-primary"
                onClick={handleCreateRegion}
                disabled={!regionName.trim()}
              >
                Create Region
              </button>
            </div>
          </div>
        </div>
      )}

      {/* Danger Zone */}
      <div className="danger-zone">
        <h4>Danger Zone</h4>
        <p>Deleting this slide set will remove all associated regions. Sessions using this slide set will no longer have slides.</p>
        <button className="btn btn-danger" onClick={handleDelete}>
          Delete Slide Set
        </button>
      </div>
    </div>
  );
}
