import React, { useEffect, useState, useCallback, useRef } from 'react';
import { useAppStore } from '../store/useAppStore';
import { useSignalR } from '../hooks/useSignalR';
import type { Question, QuestionComment } from '../types';

const API_URL = import.meta.env.VITE_API_URL || 'http://localhost:5000';

type TabType = 'recommended' | 'new' | 'answered';

interface QuestionListProps {
    presenterToken?: string;
    isReadOnly?: boolean;
}

export const QuestionList: React.FC<QuestionListProps> = ({ presenterToken, isReadOnly = false }) => {
    const { sessionId, userId, selectedQuestion, setSelectedQuestion, setCurrentSlide, isPresenterMode, questionListVersion, commentListVersion } = useAppStore();
    const { joinQuestion } = useSignalR();
    const [loading, setLoading] = useState(false);
    const [isExpanded, setIsExpanded] = useState(true);
    const [activeTab, setActiveTab] = useState<TabType>('recommended');
    const [newQuestions, setNewQuestions] = useState<Question[]>([]);
    const [popularQuestions, setPopularQuestions] = useState<Question[]>([]);
    // デフォルトは全展開: collapsedに入っているものだけ閉じる
    const [collapsedComments, setCollapsedComments] = useState<Set<string>>(new Set());
    const [comments, setComments] = useState<Record<string, QuestionComment[]>>({});
    const [commentInputs, setCommentInputs] = useState<Record<string, string>>({});
    const fetchedCommentIds = useRef<Set<string>>(new Set());

    const fetchQuestions = useCallback(async () => {
        if (!sessionId) return;

        setLoading(true);
        try {
            const response = await fetch(
                `${API_URL}/api/questions?sessionId=${sessionId}&tab=${activeTab}&userId=${userId}`
            );
            if (response.ok) {
                const data = await response.json();
                setNewQuestions(data.newQuestions || []);
                setPopularQuestions(data.popularQuestions || []);
            }
        } catch (error) {
            console.error('Failed to fetch questions:', error);
        } finally {
            setLoading(false);
        }
    }, [sessionId, activeTab, userId]);

    useEffect(() => {
        fetchQuestions();
    }, [fetchQuestions, questionListVersion, commentListVersion]);

    const fetchCommentsForQuestion = useCallback(async (questionId: string) => {
        try {
            const response = await fetch(
                `${API_URL}/api/questions/${questionId}/comments?userId=${userId}`
            );
            if (response.ok) {
                const data = await response.json();
                setComments(prev => ({ ...prev, [questionId]: data }));
            }
        } catch (error) {
            console.error('Failed to fetch comments:', error);
        }
    }, [userId]);

    // コメント数>0の質問のコメントを自動取得
    useEffect(() => {
        const allQuestions = [...newQuestions, ...popularQuestions];
        const questionsWithComments = allQuestions.filter(q => (q.commentCount || 0) > 0);

        questionsWithComments.forEach(q => {
            // 初回ロードまたはcommentListVersion変更時に取得
            if (!fetchedCommentIds.current.has(q.id) || commentListVersion > 0) {
                fetchedCommentIds.current.add(q.id);
                fetchCommentsForQuestion(q.id);
            }
        });
    }, [newQuestions, popularQuestions, commentListVersion, fetchCommentsForQuestion]);

    // commentListVersionが変わったら全表示中コメントを再取得
    useEffect(() => {
        if (commentListVersion === 0) return;
        const allQuestions = [...newQuestions, ...popularQuestions];
        allQuestions.forEach(q => {
            if ((q.commentCount || 0) > 0 && !collapsedComments.has(q.id)) {
                fetchCommentsForQuestion(q.id);
            }
        });
    // eslint-disable-next-line react-hooks/exhaustive-deps
    }, [commentListVersion]);

    const handleQuestionClick = (question: Question) => {
        if (selectedQuestion?.id === question.id) {
            setSelectedQuestion(null);
        } else {
            setSelectedQuestion(question);
            setCurrentSlide(question.slideNumber);
        }
    };

    const handleJoinQuestion = async (e: React.MouseEvent, questionId: string) => {
        e.stopPropagation();
        if (!userId || isReadOnly) return;

        await joinQuestion(questionId);
        fetchQuestions();
    };

    const handleLike = async (e: React.MouseEvent, questionId: string, isLiked: boolean) => {
        e.stopPropagation();
        if (!userId || isReadOnly) return;

        try {
            if (isLiked) {
                await fetch(`${API_URL}/api/questions/${questionId}/like?userId=${userId}`, {
                    method: 'DELETE',
                });
            } else {
                await fetch(`${API_URL}/api/questions/${questionId}/like`, {
                    method: 'POST',
                    headers: { 'Content-Type': 'application/json' },
                    body: JSON.stringify({ userId }),
                });
            }
            fetchQuestions();
        } catch (error) {
            console.error('Failed to toggle like:', error);
        }
    };

    const handleMarkAnswered = async (e: React.MouseEvent, questionId: string, currentState: boolean) => {
        e.stopPropagation();
        if (!presenterToken) return;

        try {
            await fetch(`${API_URL}/api/questions/${questionId}/answer`, {
                method: 'PUT',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({ isAnswered: !currentState, presenterToken }),
            });
            fetchQuestions();
        } catch (error) {
            console.error('Failed to mark as answered:', error);
        }
    };

    const toggleComments = (e: React.MouseEvent, questionId: string) => {
        e.stopPropagation();
        const newCollapsed = new Set(collapsedComments);

        if (newCollapsed.has(questionId)) {
            // 展開する
            newCollapsed.delete(questionId);
            // コメントがまだ未取得なら取得
            if (!comments[questionId]) {
                fetchCommentsForQuestion(questionId);
            }
        } else {
            // 折りたたむ
            newCollapsed.add(questionId);
        }
        setCollapsedComments(newCollapsed);
    };

    const handleCommentSubmit = async (e: React.FormEvent, questionId: string) => {
        e.preventDefault();
        e.stopPropagation();
        if (isReadOnly) return;
        const content = commentInputs[questionId]?.trim();
        if (!content || !userId) return;

        try {
            const response = await fetch(`${API_URL}/api/questions/${questionId}/comments`, {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({ userId, content }),
            });
            if (response.ok) {
                const newComment = await response.json();
                setComments(prev => ({
                    ...prev,
                    [questionId]: [...(prev[questionId] || []), newComment],
                }));
                setCommentInputs(prev => ({ ...prev, [questionId]: '' }));
                fetchQuestions(); // Update comment count
            }
        } catch (error) {
            console.error('Failed to add comment:', error);
        }
    };

    const handleCommentLike = async (commentId: string, isLiked: boolean, questionId: string) => {
        if (!userId || isReadOnly) return;

        try {
            if (isLiked) {
                await fetch(`${API_URL}/api/comments/${commentId}/like?userId=${userId}`, {
                    method: 'DELETE',
                });
            } else {
                await fetch(`${API_URL}/api/comments/${commentId}/like`, {
                    method: 'POST',
                    headers: { 'Content-Type': 'application/json' },
                    body: JSON.stringify({ userId }),
                });
            }
            // Refresh comments
            const response = await fetch(
                `${API_URL}/api/questions/${questionId}/comments?userId=${userId}`
            );
            if (response.ok) {
                const data = await response.json();
                setComments(prev => ({ ...prev, [questionId]: data }));
            }
        } catch (error) {
            console.error('Failed to toggle comment like:', error);
        }
    };

    const formatTime = (dateString: string) => {
        const date = new Date(dateString);
        const now = new Date();
        const diffMs = now.getTime() - date.getTime();
        const diffMins = Math.floor(diffMs / 60000);

        if (diffMins < 1) return '今';
        if (diffMins < 60) return `${diffMins}分前`;
        if (diffMins < 1440) return `${Math.floor(diffMins / 60)}時間前`;
        return date.toLocaleDateString('ja-JP');
    };

    const allQuestions = activeTab === 'recommended'
        ? [...newQuestions, ...popularQuestions]
        : activeTab === 'new'
            ? newQuestions
            : popularQuestions;

    const isCommentOpen = (questionId: string) => !collapsedComments.has(questionId);

    const renderQuestion = (question: Question, isNew: boolean = false) => {
        const commentCount = question.commentCount || 0;
        const open = isCommentOpen(question.id);

        return (
            <div
                key={question.id}
                className={`question-card ${selectedQuestion?.id === question.id ? 'selected' : ''} ${question.isAnswered ? 'answered' : ''}`}
                onClick={() => handleQuestionClick(question)}
            >
                <div className="question-meta">
                    <div className="question-badges">
                        {isNew && <span className="new-badge">NEW</span>}
                        {question.isAnswered && <span className="answered-badge">回答済み</span>}
                        <span className="question-slide">スライド {question.slideNumber}</span>
                    </div>
                    <span className="question-time">{formatTime(question.createdAt)}</span>
                </div>

                <div className="question-content">{question.content}</div>

                <div className="question-actions">
                    <button
                        className={`action-btn like-btn ${question.isLikedByMe ? 'liked' : ''}`}
                        onClick={(e) => handleLike(e, question.id, question.isLikedByMe || false)}
                        disabled={isReadOnly}
                        style={isReadOnly ? { opacity: 0.5, cursor: 'not-allowed' } : undefined}
                    >
                        👍 {question.likeCount || 0}
                    </button>
                    <button
                        className={`action-btn comment-toggle-btn ${open ? 'open' : ''}`}
                        onClick={(e) => toggleComments(e, question.id)}
                    >
                        {open ? '▲' : '▼'} 💬 {commentCount}件
                    </button>
                    {isPresenterMode && presenterToken && (
                        <button
                            className={`action-btn answer-btn ${question.isAnswered ? 'answered' : ''}`}
                            onClick={(e) => handleMarkAnswered(e, question.id, question.isAnswered || false)}
                        >
                            {question.isAnswered ? '✓ 回答済み' : '回答済みにする'}
                        </button>
                    )}
                    {!isReadOnly && (
                        <button
                            className="action-btn endorse-btn"
                            onClick={(e) => handleJoinQuestion(e, question.id)}
                        >
                            🙋 乗っかる
                        </button>
                    )}
                    <span className="contributor-badge">👥 {question.contributorCount}人</span>
                </div>

                {open && (
                    <div className="comments-section" onClick={(e) => e.stopPropagation()}>
                        {commentCount > 0 && (
                            <div className="comments-list">
                                {(comments[question.id] || []).map((comment) => (
                                    <div key={comment.id} className="comment-item">
                                        <div className="comment-content">{comment.content}</div>
                                        <div className="comment-meta">
                                            <button
                                                className={`comment-like-btn ${comment.isLikedByMe ? 'liked' : ''}`}
                                                onClick={() => handleCommentLike(comment.id, comment.isLikedByMe, question.id)}
                                                disabled={isReadOnly}
                                                style={isReadOnly ? { opacity: 0.5, cursor: 'not-allowed' } : undefined}
                                            >
                                                👍 {comment.likeCount}
                                            </button>
                                            <span className="comment-time">{formatTime(comment.createdAt)}</span>
                                        </div>
                                    </div>
                                ))}
                            </div>
                        )}
                        {!isReadOnly && (
                            <form className="comment-input-form" onSubmit={(e) => handleCommentSubmit(e, question.id)}>
                                <input
                                    type="text"
                                    className="comment-input"
                                    placeholder="コメントを入力..."
                                    value={commentInputs[question.id] || ''}
                                    onChange={(e) => setCommentInputs(prev => ({ ...prev, [question.id]: e.target.value }))}
                                />
                                <button type="submit" className="comment-submit-btn">送信</button>
                            </form>
                        )}
                    </div>
                )}
            </div>
        );
    };

    return (
        <div className={`question-panel ${isExpanded ? 'expanded' : 'collapsed'}`}>
            <div className="question-panel-header" onClick={() => setIsExpanded(!isExpanded)}>
                <h3>
                    <span className="question-icon">💬</span>
                    質問一覧
                    <span className="question-count">{allQuestions.length}</span>
                </h3>
                <button className="expand-btn">{isExpanded ? '▼' : '▲'}</button>
            </div>

            {isExpanded && (
                <>
                    <div className="question-tabs">
                        <button
                            className={`tab-btn ${activeTab === 'recommended' ? 'active' : ''}`}
                            onClick={() => setActiveTab('recommended')}
                        >
                            おすすめ
                        </button>
                        <button
                            className={`tab-btn ${activeTab === 'new' ? 'active' : ''}`}
                            onClick={() => setActiveTab('new')}
                        >
                            新着
                        </button>
                        <button
                            className={`tab-btn ${activeTab === 'answered' ? 'active' : ''}`}
                            onClick={() => setActiveTab('answered')}
                        >
                            回答済み
                        </button>
                    </div>

                    <div className="question-list">
                        {loading && <div className="question-loading">読み込み中...</div>}

                        {!loading && allQuestions.length === 0 && (
                            <div className="question-empty">
                                {activeTab === 'answered' ? '回答済みの質問はありません' : 'まだ質問がありません'}
                            </div>
                        )}

                        {!loading && activeTab === 'recommended' && (
                            <>
                                {newQuestions.length > 0 && (
                                    <div className="question-section">
                                        <div className="section-header">📢 新着の質問</div>
                                        {newQuestions.map((q) => renderQuestion(q, true))}
                                    </div>
                                )}
                                {popularQuestions.length > 0 && (
                                    <div className="question-section">
                                        <div className="section-header">🔥 人気の質問</div>
                                        {popularQuestions.map((q) => renderQuestion(q, false))}
                                    </div>
                                )}
                            </>
                        )}

                        {!loading && activeTab !== 'recommended' && (
                            <>
                                {(activeTab === 'new' ? newQuestions : popularQuestions).map((q) =>
                                    renderQuestion(q, false)
                                )}
                            </>
                        )}
                    </div>
                </>
            )}
        </div>
    );
};
