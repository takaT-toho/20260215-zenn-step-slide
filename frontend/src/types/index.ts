export type PinType = 'question' | 'attention' | 'custom';

export interface Pin {
    id: string;
    slideNumber: number;
    x: number;
    y: number;
    createdAt: string;
    tags?: Tag[];
    type?: PinType;
    customContent?: string;
}

// ヒートマップ用の集計ポイント
export interface AttentionHeatmapPoint {
    x: number;
    y: number;
    count: number;
    intensity: number; // 0.0 - 1.0
}

export interface Tag {
    id: number;
    code: string;
    nameJa: string;
    nameEn: string;
    descriptionJa: string;
    descriptionEn: string;
}

export interface PinCluster {
    clusterId: string;
    slideNumber: number;
    tagName: string;
    tagId?: number;
    participantCount: number;
    participantUserIds?: string[];
    message: string;
}

// ハイタッチ関連
export interface HighFiveState {
    requestId: string;
    clusterId: string;
    expiresAt: string;
    status: 'waiting' | 'completed' | 'expired';
}

export interface QuestionCandidate {
    question: string;
    intent: string;
}

export interface QuestionCreationContext {
    slideNumber: number;
    tagId: number;
    tagName: string;
    x: number;
    y: number;
    regionName?: string;
}

export interface Question {
    id: string;
    slideNumber: number;
    content: string;
    contributorCount: number;
    displayName: string;
    createdAt: string;
    x: number;
    y: number;
    likeCount?: number;
    commentCount?: number;
    isLikedByMe?: boolean;
    isAnswered?: boolean;
    answeredAt?: string;
}

export interface QuestionComment {
    id: string;
    content: string;
    likeCount: number;
    isLikedByMe: boolean;
    createdAt: string;
}

export interface Session {
    id: string;
    title: string;
    description?: string;
    isActive: boolean;
}

export interface Region {
    id: string;
    slideNumber: number;
    name: string;
    x1: number;
    y1: number;
    x2: number;
    y2: number;
}

// SlideSet types for admin panel
export interface SlideSet {
    id: string;
    name: string;
    description?: string;
    totalSlides: number;
    slideAspectRatio: number;
    createdAt: string;
    activeSessionCount?: number;
    regions?: SlideSetRegion[];
    speakerNotes?: Record<number, string>;
}

export interface SlideSetRegion {
    id: string;
    slideNumber: number;
    name: string;
    x1: number;
    y1: number;
    x2: number;
    y2: number;
}

export interface SessionSummary {
    id: string;
    title: string;
    description?: string;
    isActive: boolean;
    createdAt: string;
    slideSetId?: string;
    slideSetName?: string;
    totalSlides: number;
}

export interface SessionDetail {
    id: string;
    title: string;
    description?: string;
    isActive: boolean;
    createdAt: string;
    endedAt?: string;
    lastActivityAt: string;
    currentSlide: number;
    totalSlides: number;
    slideAspectRatio: number;
    slideSetId?: string;
    slideSetName?: string;
    hasSlides: boolean;
}

// Analytics types
export interface SessionAnalytics {
    sessionId: string;
    sessionTitle: string;
    totalSlides: number;
    totalPins: number;
    totalParticipants: number;
    totalQuestions: number;
    answeredQuestions: number;
    totalLikes: number;
    totalComments: number;
    slideAnalytics: SlideAnalytics[];
    questions: QuestionAnalytics[];
    tagDistribution: TagStat[];
    createdAt: string;
    endedAt?: string;
}

export interface SlideAnalytics {
    slideNumber: number;
    totalPins: number;
    questionPins: number;
    attentionPins: number;
    customPins: number;
    questionCount: number;
    totalLikes: number;
    heatmapPoints: HeatmapPoint[];
}

export interface QuestionAnalytics {
    id: string;
    slideNumber: number;
    content: string;
    contributorCount: number;
    likeCount: number;
    commentCount: number;
    isAnswered: boolean;
    answeredAt?: string;
    createdAt: string;
    x: number;
    y: number;
}

export interface HeatmapPoint {
    x: number;
    y: number;
    count: number;
    intensity: number;
}

export interface TagStat {
    tagName: string;
    count: number;
}
