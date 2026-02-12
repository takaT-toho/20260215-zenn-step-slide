interface SlideUploadOverlayProps {
  isVisible: boolean;
  fileName: string;
}

export function SlideUploadOverlay({ isVisible, fileName }: SlideUploadOverlayProps) {
  if (!isVisible) return null;

  return (
    <div className="overlay-backdrop">
      <div className="glass-modal upload-overlay-modal">
        <div className="upload-overlay-content">
          <div className="spinner upload-overlay-spinner"></div>
          <h3>スライドを変換中...</h3>
          <p className="upload-overlay-filename">{fileName}</p>
          <div className="upload-overlay-progress-bar">
            <div className="upload-overlay-progress-fill"></div>
          </div>
          <p className="upload-overlay-hint">LibreOfficeで変換しています。しばらくお待ちください。</p>
        </div>
      </div>
    </div>
  );
}
