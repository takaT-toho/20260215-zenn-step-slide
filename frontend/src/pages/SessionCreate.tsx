import { useState, useRef } from 'react';
import { useNavigate } from 'react-router-dom';

const API_URL = import.meta.env.VITE_API_URL || 'http://localhost:5000';

interface SessionCreatedResponse {
  id: string;
  title: string;
  description: string | null;
  presenterToken: string;
}

interface SlideUploadResponse {
  totalSlides: number;
  aspectRatio: number;
  message: string;
}

export function SessionCreate() {
  const navigate = useNavigate();
  const [title, setTitle] = useState('');
  const [description, setDescription] = useState('');
  const [isLoading, setIsLoading] = useState(false);
  const [createdSession, setCreatedSession] = useState<SessionCreatedResponse | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [selectedFile, setSelectedFile] = useState<File | null>(null);
  const [isUploading, setIsUploading] = useState(false);
  const [uploadResult, setUploadResult] = useState<SlideUploadResponse | null>(null);
  const [uploadError, setUploadError] = useState<string | null>(null);
  const fileInputRef = useRef<HTMLInputElement>(null);

  const handleFileChange = (e: React.ChangeEvent<HTMLInputElement>) => {
    const file = e.target.files?.[0];
    if (file) {
      const extension = file.name.split('.').pop()?.toLowerCase();
      if (extension !== 'pptx' && extension !== 'ppt') {
        setError('PowerPointファイル (.pptx, .ppt) のみアップロードできます');
        setSelectedFile(null);
        if (fileInputRef.current) {
          fileInputRef.current.value = '';
        }
        return;
      }
      setSelectedFile(file);
      setError(null);
    }
  };

  const uploadSlides = async (session: SessionCreatedResponse, file: File) => {
    setIsUploading(true);
    setUploadError(null);

    try {
      const formData = new FormData();
      formData.append('file', file);

      const response = await fetch(
        `${API_URL}/api/sessions/${session.id}/slides?token=${session.presenterToken}`,
        {
          method: 'POST',
          body: formData,
        }
      );

      if (!response.ok) {
        const errorText = await response.text();
        throw new Error(errorText || 'スライドのアップロードに失敗しました');
      }

      const data: SlideUploadResponse = await response.json();
      setUploadResult(data);
    } catch (err) {
      setUploadError(err instanceof Error ? err.message : 'アップロードエラーが発生しました');
    } finally {
      setIsUploading(false);
    }
  };

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!title.trim()) {
      setError('セッションタイトルを入力してください');
      return;
    }

    setIsLoading(true);
    setError(null);

    try {
      const response = await fetch(`${API_URL}/api/sessions`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ title: title.trim(), description: description.trim() || null }),
      });

      if (!response.ok) {
        throw new Error('セッションの作成に失敗しました');
      }

      const data: SessionCreatedResponse = await response.json();
      setCreatedSession(data);

      // Upload slides if file was selected
      if (selectedFile) {
        await uploadSlides(data, selectedFile);
      }
    } catch (err) {
      setError(err instanceof Error ? err.message : 'エラーが発生しました');
    } finally {
      setIsLoading(false);
    }
  };

  const getPresenterUrl = () => {
    if (!createdSession) return '';
    const baseUrl = window.location.origin;
    return `${baseUrl}/presenter?session=${createdSession.id}&token=${createdSession.presenterToken}`;
  };

  const getAudienceUrl = () => {
    if (!createdSession) return '';
    const baseUrl = window.location.origin;
    return `${baseUrl}/audience?session=${createdSession.id}`;
  };

  const copyToClipboard = async (text: string) => {
    try {
      await navigator.clipboard.writeText(text);
    } catch {
      // Fallback for older browsers
      const textarea = document.createElement('textarea');
      textarea.value = text;
      document.body.appendChild(textarea);
      textarea.select();
      document.execCommand('copy');
      document.body.removeChild(textarea);
    }
  };

  if (createdSession) {
    return (
      <div className="session-create-container">
        <div className="session-create-card success">
          <h1>セッションが作成されました</h1>
          <div className="session-info">
            <h2>{createdSession.title}</h2>
            {createdSession.description && <p>{createdSession.description}</p>}
          </div>

          {/* Slide upload status */}
          {selectedFile && (
            <div className="slide-upload-status">
              {isUploading && (
                <div className="upload-progress">
                  <div className="spinner"></div>
                  <span>スライドを変換中...</span>
                </div>
              )}
              {uploadResult && (
                <div className="upload-success">
                  ✓ {uploadResult.totalSlides}枚のスライドがアップロードされました
                </div>
              )}
              {uploadError && (
                <div className="upload-error">
                  ✗ アップロードエラー: {uploadError}
                </div>
              )}
            </div>
          )}

          <div className="url-section">
            <div className="url-group">
              <label>発表者URL（あなた用）</label>
              <div className="url-input-group">
                <input type="text" readOnly value={getPresenterUrl()} />
                <button onClick={() => copyToClipboard(getPresenterUrl())} className="copy-btn">
                  コピー
                </button>
              </div>
              <p className="url-note">このURLは他の人に共有しないでください</p>
            </div>

            <div className="url-group">
              <label>聴衆URL（参加者用）</label>
              <div className="url-input-group">
                <input type="text" readOnly value={getAudienceUrl()} />
                <button onClick={() => copyToClipboard(getAudienceUrl())} className="copy-btn">
                  コピー
                </button>
              </div>
              <p className="url-note">このURLを参加者に共有してください</p>
            </div>
          </div>

          <div className="action-buttons">
            <button 
              onClick={() => navigate(getPresenterUrl().replace(window.location.origin, ''))} 
              className="primary-btn"
              disabled={isUploading}
            >
              発表者画面を開く
            </button>
            <button onClick={() => {
              setCreatedSession(null);
              setSelectedFile(null);
              setUploadResult(null);
              setUploadError(null);
              if (fileInputRef.current) {
                fileInputRef.current.value = '';
              }
            }} className="secondary-btn">
              新しいセッションを作成
            </button>
          </div>
        </div>
      </div>
    );
  }

  return (
    <div className="session-create-container">
      <div className="session-create-card">
        <h1>新しいセッションを作成</h1>
        <form onSubmit={handleSubmit}>
          <div className="form-group">
            <label htmlFor="title">セッションタイトル *</label>
            <input
              id="title"
              type="text"
              value={title}
              onChange={(e) => setTitle(e.target.value)}
              placeholder="例: 第3回プロジェクト進捗報告"
              disabled={isLoading}
            />
          </div>

          <div className="form-group">
            <label htmlFor="description">説明（任意）</label>
            <textarea
              id="description"
              value={description}
              onChange={(e) => setDescription(e.target.value)}
              placeholder="セッションの説明を入力してください"
              rows={3}
              disabled={isLoading}
            />
          </div>

          <div className="form-group">
            <label htmlFor="slides">スライドファイル（任意）</label>
            <input
              ref={fileInputRef}
              id="slides"
              type="file"
              accept=".pptx,.ppt"
              onChange={handleFileChange}
              disabled={isLoading}
              className="file-input"
            />
            {selectedFile && (
              <p className="file-info">
                選択中: {selectedFile.name} ({(selectedFile.size / 1024 / 1024).toFixed(2)} MB)
              </p>
            )}
            <p className="url-note">PowerPointファイル (.pptx, .ppt) をアップロードできます</p>
          </div>

          {error && <div className="error-message">{error}</div>}

          <button type="submit" className="submit-btn" disabled={isLoading}>
            {isLoading ? '作成中...' : 'セッションを作成'}
          </button>
        </form>
      </div>
    </div>
  );
}
