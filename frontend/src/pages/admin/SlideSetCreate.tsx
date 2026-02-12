import { useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { SlideUploadOverlay } from '../../components/SlideUploadOverlay';

const API_BASE = import.meta.env.VITE_API_URL || 'http://localhost:5000';

export function SlideSetCreate() {
  const navigate = useNavigate();
  const [name, setName] = useState('');
  const [description, setDescription] = useState('');
  const [file, setFile] = useState<File | null>(null);
  const [isLoading, setIsLoading] = useState(false);
  const [isUploading, setIsUploading] = useState(false);
  const [error, setError] = useState('');

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!name.trim()) {
      setError('Name is required');
      return;
    }

    setIsLoading(true);
    setError('');

    try {
      // Create SlideSet
      const createRes = await fetch(`${API_BASE}/api/slidesets`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ name: name.trim(), description: description.trim() || null }),
      });

      if (!createRes.ok) {
        throw new Error('Failed to create slide set');
      }

      const slideSet = await createRes.json();

      // Upload slides if file is provided
      if (file) {
        setIsUploading(true);
        const formData = new FormData();
        formData.append('file', file);

        const uploadRes = await fetch(`${API_BASE}/api/slidesets/${slideSet.id}/slides`, {
          method: 'POST',
          body: formData,
        });

        setIsUploading(false);
        if (!uploadRes.ok) {
          throw new Error('Failed to upload slides');
        }
      }

      navigate(`/admin/slidesets/${slideSet.id}`);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'An error occurred');
      setIsUploading(false);
    } finally {
      setIsLoading(false);
    }
  };

  return (
    <div className="admin-form-container">
      <SlideUploadOverlay isVisible={isUploading} fileName={file?.name || ''} />
      <div className="admin-form-card">
        <h2>Create Slide Set</h2>

        {error && <div className="error-message">{error}</div>}

        <form onSubmit={handleSubmit}>
          <div className="admin-form-group">
            <label htmlFor="name">Name *</label>
            <input
              id="name"
              type="text"
              value={name}
              onChange={(e) => setName(e.target.value)}
              placeholder="Enter slide set name"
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
            <label htmlFor="file">PowerPoint File (optional)</label>
            <input
              id="file"
              type="file"
              accept=".pptx,.ppt"
              onChange={(e) => setFile(e.target.files?.[0] || null)}
              className="file-input"
              disabled={isLoading}
            />
            {file && <div className="file-info">{file.name}</div>}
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
              {isLoading ? 'Creating...' : 'Create Slide Set'}
            </button>
          </div>
        </form>
      </div>
    </div>
  );
}
