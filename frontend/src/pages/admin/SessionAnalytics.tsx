import { useState, useEffect, useCallback } from 'react';
import { useParams, Link } from 'react-router-dom';
import type { SessionAnalytics as SessionAnalyticsType, SlideAnalytics, QuestionAnalytics } from '../../types';

const API_BASE = import.meta.env.VITE_API_URL || 'http://localhost:5000';

export function SessionAnalytics() {
  const { id } = useParams<{ id: string }>();
  const [analytics, setAnalytics] = useState<SessionAnalyticsType | null>(null);
  const [isLoading, setIsLoading] = useState(true);
  const [error, setError] = useState('');
  const [selectedSlide, setSelectedSlide] = useState<number | null>(null);
  const [questionFilter, setQuestionFilter] = useState<'all' | 'answered' | 'unanswered'>('all');
  const [questionSort, setQuestionSort] = useState<'likes' | 'recent' | 'slide'>('likes');

  const fetchAnalytics = useCallback(async () => {
    try {
      const res = await fetch(`${API_BASE}/api/sessions/${id}/analytics`);
      if (!res.ok) throw new Error('Failed to load analytics');
      const data = await res.json();
      setAnalytics(data);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'An error occurred');
    } finally {
      setIsLoading(false);
    }
  }, [id]);

  useEffect(() => {
    fetchAnalytics();
  }, [fetchAnalytics]);

  if (isLoading) return <div className="loading-container">Loading analytics...</div>;
  if (error) return <div className="error-message">{error}</div>;
  if (!analytics) return <div className="error-message">Analytics not found</div>;

  // Filter and sort questions
  const filteredQuestions = analytics.questions
    .filter(q => {
      if (questionFilter === 'answered') return q.isAnswered;
      if (questionFilter === 'unanswered') return !q.isAnswered;
      return true;
    })
    .filter(q => selectedSlide === null || q.slideNumber === selectedSlide)
    .sort((a, b) => {
      if (questionSort === 'likes') return b.likeCount - a.likeCount;
      if (questionSort === 'recent') return new Date(b.createdAt).getTime() - new Date(a.createdAt).getTime();
      return a.slideNumber - b.slideNumber;
    });

  // Find most active slide
  const mostActiveSlide = analytics.slideAnalytics.reduce((max, slide) =>
    slide.totalPins > max.totalPins ? slide : max, analytics.slideAnalytics[0]);

  return (
    <div className="analytics-container">
      {/* Header */}
      <div className="analytics-header">
        <div>
          <Link to={`/admin/sessions/${id}`} className="back-link">← Back to Session</Link>
          <h1>{analytics.sessionTitle}</h1>
          <p className="analytics-subtitle">
            Session Analytics • {new Date(analytics.createdAt).toLocaleDateString('ja-JP')}
          </p>
        </div>
      </div>

      {/* Summary Stats */}
      <div className="analytics-summary">
        <div className="stat-card">
          <div className="stat-icon">👥</div>
          <div className="stat-content">
            <div className="stat-value">{analytics.totalParticipants}</div>
            <div className="stat-label">参加者</div>
          </div>
        </div>
        <div className="stat-card">
          <div className="stat-icon">📍</div>
          <div className="stat-content">
            <div className="stat-value">{analytics.totalPins}</div>
            <div className="stat-label">ピン数</div>
          </div>
        </div>
        <div className="stat-card">
          <div className="stat-icon">❓</div>
          <div className="stat-content">
            <div className="stat-value">{analytics.totalQuestions}</div>
            <div className="stat-label">質問数</div>
          </div>
        </div>
        <div className="stat-card">
          <div className="stat-icon">✅</div>
          <div className="stat-content">
            <div className="stat-value">{analytics.answeredQuestions}/{analytics.totalQuestions}</div>
            <div className="stat-label">回答済み</div>
          </div>
        </div>
        <div className="stat-card">
          <div className="stat-icon">👍</div>
          <div className="stat-content">
            <div className="stat-value">{analytics.totalLikes}</div>
            <div className="stat-label">いいね</div>
          </div>
        </div>
        <div className="stat-card">
          <div className="stat-icon">💬</div>
          <div className="stat-content">
            <div className="stat-value">{analytics.totalComments}</div>
            <div className="stat-label">コメント</div>
          </div>
        </div>
      </div>

      {/* Tag Distribution */}
      {analytics.tagDistribution.length > 0 && (
        <div className="analytics-section">
          <h2>タグ分布</h2>
          <p className="section-description">聴衆がどのような疑問を持ったか</p>
          <div className="tag-distribution">
            {analytics.tagDistribution.map((tag) => (
              <div key={tag.tagName} className="tag-bar">
                <div className="tag-name">{tag.tagName}</div>
                <div className="tag-bar-container">
                  <div
                    className="tag-bar-fill"
                    style={{
                      width: `${(tag.count / analytics.tagDistribution[0].count) * 100}%`,
                    }}
                  />
                </div>
                <div className="tag-count">{tag.count}</div>
              </div>
            ))}
          </div>
        </div>
      )}

      {/* Slide Activity */}
      <div className="analytics-section">
        <h2>スライド別の反応</h2>
        <p className="section-description">
          最もアクティブ: スライド {mostActiveSlide?.slideNumber} ({mostActiveSlide?.totalPins} pins)
        </p>
        <div className="slide-activity-grid">
          {analytics.slideAnalytics.map((slide) => (
            <SlideActivityCard
              key={slide.slideNumber}
              slide={slide}
              sessionId={id!}
              isSelected={selectedSlide === slide.slideNumber}
              onClick={() => setSelectedSlide(
                selectedSlide === slide.slideNumber ? null : slide.slideNumber
              )}
              maxPins={mostActiveSlide?.totalPins || 1}
            />
          ))}
        </div>
      </div>

      {/* Heatmap Viewer */}
      {selectedSlide && (
        <div className="analytics-section">
          <h2>スライド {selectedSlide} のヒートマップ</h2>
          <SlideHeatmapViewer
            sessionId={id!}
            slideNumber={selectedSlide}
            slideAnalytics={analytics.slideAnalytics.find(s => s.slideNumber === selectedSlide)!}
          />
        </div>
      )}

      {/* Questions */}
      <div className="analytics-section">
        <div className="section-header-row">
          <div>
            <h2>質問一覧</h2>
            <p className="section-description">
              {filteredQuestions.length} 件の質問
              {selectedSlide && ` (スライド ${selectedSlide})`}
            </p>
          </div>
          <div className="filter-controls">
            <select
              value={questionFilter}
              onChange={(e) => setQuestionFilter(e.target.value as typeof questionFilter)}
              className="filter-select"
            >
              <option value="all">すべて</option>
              <option value="answered">回答済み</option>
              <option value="unanswered">未回答</option>
            </select>
            <select
              value={questionSort}
              onChange={(e) => setQuestionSort(e.target.value as typeof questionSort)}
              className="filter-select"
            >
              <option value="likes">いいね順</option>
              <option value="recent">新しい順</option>
              <option value="slide">スライド順</option>
            </select>
          </div>
        </div>

        <div className="questions-list">
          {filteredQuestions.length === 0 ? (
            <div className="empty-state">
              <p>該当する質問がありません</p>
            </div>
          ) : (
            filteredQuestions.map((question) => (
              <QuestionCard key={question.id} question={question} />
            ))
          )}
        </div>
      </div>
    </div>
  );
}

// Sub-components

function SlideActivityCard({
  slide,
  sessionId,
  isSelected,
  onClick,
  maxPins,
}: {
  slide: SlideAnalytics;
  sessionId: string;
  isSelected: boolean;
  onClick: () => void;
  maxPins: number;
}) {
  const activityLevel = slide.totalPins / maxPins;
  const activityColor = activityLevel > 0.7 ? '#ef4444' :
                        activityLevel > 0.4 ? '#f59e0b' :
                        activityLevel > 0.1 ? '#38bdf8' : '#64748b';

  return (
    <div
      className={`slide-activity-card ${isSelected ? 'selected' : ''}`}
      onClick={onClick}
    >
      <div className="slide-thumbnail">
        <img
          src={`${API_BASE}/api/sessions/${sessionId}/slides/${slide.slideNumber}`}
          alt={`Slide ${slide.slideNumber}`}
          onError={(e) => {
            (e.target as HTMLImageElement).style.display = 'none';
          }}
        />
        <div className="slide-number-badge">{slide.slideNumber}</div>
        {slide.totalPins > 0 && (
          <div
            className="activity-indicator"
            style={{ backgroundColor: activityColor }}
          >
            {slide.totalPins}
          </div>
        )}
      </div>
      <div className="slide-stats">
        <span title="ピン数">📍 {slide.totalPins}</span>
        <span title="質問数">❓ {slide.questionCount}</span>
        {slide.totalLikes > 0 && <span title="いいね">👍 {slide.totalLikes}</span>}
      </div>
    </div>
  );
}

function SlideHeatmapViewer({
  sessionId,
  slideNumber,
  slideAnalytics,
}: {
  sessionId: string;
  slideNumber: number;
  slideAnalytics: SlideAnalytics;
}) {
  return (
    <div className="heatmap-viewer">
      <div className="heatmap-slide-container">
        <img
          src={`${API_BASE}/api/sessions/${sessionId}/slides/${slideNumber}`}
          alt={`Slide ${slideNumber}`}
          className="heatmap-slide-image"
        />
        {/* Heatmap overlay */}
        {slideAnalytics.heatmapPoints.map((point, idx) => (
          <div
            key={idx}
            className="heatmap-point-large"
            style={{
              left: `${point.x}%`,
              top: `${point.y}%`,
              opacity: 0.3 + point.intensity * 0.6,
              transform: `translate(-50%, -50%) scale(${0.8 + point.intensity * 0.7})`,
            }}
            title={`${point.count} pins`}
          >
            <span className="heatmap-count">{point.count}</span>
          </div>
        ))}
      </div>
      <div className="heatmap-legend">
        <div className="legend-item">
          <span className="legend-color low"></span>
          <span>少ない</span>
        </div>
        <div className="legend-item">
          <span className="legend-color medium"></span>
          <span>普通</span>
        </div>
        <div className="legend-item">
          <span className="legend-color high"></span>
          <span>多い</span>
        </div>
      </div>
    </div>
  );
}

function QuestionCard({ question }: { question: QuestionAnalytics }) {
  return (
    <div className={`analytics-question-card ${question.isAnswered ? 'answered' : ''}`}>
      <div className="question-header">
        <span className="question-slide-badge">スライド {question.slideNumber}</span>
        {question.isAnswered && <span className="answered-badge">回答済み</span>}
        <span className="question-time">
          {new Date(question.createdAt).toLocaleString('ja-JP')}
        </span>
      </div>
      <p className="question-content">{question.content}</p>
      <div className="question-stats">
        <span title="共同作成者">👥 {question.contributorCount}人で作成</span>
        <span title="いいね">👍 {question.likeCount}</span>
        <span title="コメント">💬 {question.commentCount}</span>
      </div>
    </div>
  );
}
