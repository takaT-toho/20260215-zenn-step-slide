import { QRCodeSVG } from 'qrcode.react';

interface QRCodeDisplayProps {
  url: string;
  title?: string;
  size?: number;
}

export function QRCodeDisplay({ url, title, size = 200 }: QRCodeDisplayProps) {
  const copyToClipboard = () => {
    navigator.clipboard.writeText(url);
  };

  return (
    <div className="qr-section">
      {title && <h3>{title}</h3>}
      <div className="qr-code-wrapper">
        <QRCodeSVG value={url} size={size} level="M" />
      </div>
      <p className="qr-url">{url}</p>
      <button className="btn btn-secondary" onClick={copyToClipboard}>
        Copy URL
      </button>
    </div>
  );
}
