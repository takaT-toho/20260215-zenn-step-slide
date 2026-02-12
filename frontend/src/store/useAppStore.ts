import { create } from 'zustand';
import type { Pin, PinCluster, Question, Tag, Region, AttentionHeatmapPoint, HighFiveState, QuestionCandidate, QuestionCreationContext } from '../types';

// ピンに乗っかられた通知（ピン作成者向け）
export interface PinRideNotification {
    tagName: string;
    slideNumber: number;
    riderCount: number;
    message: string;
}

// ピンが質問になった通知（乗っかった人向け）
export interface PinBecameQuestionNotification {
    questionId: string;
    content: string;
    tagName: string;
    slideNumber: number;
    contributorCount: number;
    message: string;
}

interface AppState {
    // Session
    sessionId: string | null;
    setSessionId: (id: string | null) => void;
    isSessionActive: boolean;
    setSessionActive: (active: boolean) => void;

    // SlideSet (if using new structure)
    slideSetId: string | null;
    setSlideSetId: (id: string | null) => void;

    // User
    userId: string | null;
    setUserId: (id: string | null) => void;

    // Slides
    currentSlide: number;
    totalSlides: number;
    slideAspectRatio: number; // width / height (e.g., 16/9 = 1.777...)
    setCurrentSlide: (slide: number) => void;
    setTotalSlides: (total: number) => void;
    setSlideAspectRatio: (ratio: number) => void;

    // Pins
    pins: Pin[];
    addPin: (pin: Pin) => void;
    removePin: (pinId: string) => void;
    updatePinTags: (pinId: string, tags: Tag[]) => void;
    updatePinType: (pinId: string, type: Pin['type']) => void;

    // Tags (master data)
    availableTags: Tag[];
    setAvailableTags: (tags: Tag[]) => void;

    // Selected pin for tagging
    selectedPinId: string | null;
    setSelectedPinId: (id: string | null) => void;

    // Matches
    matches: PinCluster[];
    addMatch: (match: PinCluster) => void;
    clearMatches: () => void;

    // High Five
    highFiveState: HighFiveState | null;
    setHighFiveState: (state: HighFiveState | null) => void;
    showHighFiveAnimation: boolean;
    setShowHighFiveAnimation: (show: boolean) => void;
    highFiveAnimationData: { clusterId: string; pairedUserIds: string[]; slideNumber: number; tagName: string; centerX: number; centerY: number; isGroupJoin?: boolean; groupCount?: number } | null;
    setHighFiveAnimationData: (data: { clusterId: string; pairedUserIds: string[]; slideNumber: number; tagName: string; centerX: number; centerY: number; isGroupJoin?: boolean; groupCount?: number } | null) => void;
    completedClusterIds: string[];
    addCompletedClusterId: (id: string) => void;

    // Question Creation (post high-five)
    showQuestionCreation: boolean;
    setShowQuestionCreation: (show: boolean) => void;
    questionCandidates: QuestionCandidate[];
    setQuestionCandidates: (candidates: QuestionCandidate[]) => void;
    questionCreationContext: QuestionCreationContext | null;
    setQuestionCreationContext: (ctx: QuestionCreationContext | null) => void;

    // Questions
    questions: Question[];
    addQuestion: (question: Question) => void;
    updateQuestionContributorCount: (questionId: string, contributorCount: number) => void;
    questionListVersion: number;
    incrementQuestionListVersion: () => void;
    commentListVersion: number;
    incrementCommentListVersion: () => void;
    selectedQuestion: Question | null;
    setSelectedQuestion: (question: Question | null) => void;

    // Regions (presenter-defined areas)
    regions: Region[];
    setRegions: (regions: Region[]) => void;
    addRegion: (region: Region) => void;
    removeRegion: (regionId: string) => void;

    // Presenter mode
    isPresenterMode: boolean;
    setPresenterMode: (mode: boolean) => void;

    // Heatmap (気になるマーク)
    heatmapPoints: Record<number, AttentionHeatmapPoint[]>; // slideNumber -> points
    setHeatmapPoints: (slideNumber: number, points: AttentionHeatmapPoint[]) => void;

    // Interest Heatmap (他ユーザーのピン・質問位置)
    interestHeatmapPoints: Record<number, AttentionHeatmapPoint[]>;
    setInterestHeatmapPoints: (slideNumber: number, points: AttentionHeatmapPoint[]) => void;
    showInterestHeatmap: boolean;
    toggleInterestHeatmap: () => void;

    // UI state
    // ピン作成後にTagSelectorを開くかどうかのフラグ（スライドクリック時のみtrue）
    isAwaitingTagSelection: boolean;
    setAwaitingTagSelection: (value: boolean) => void;
    showTagSelector: boolean;
    setShowTagSelector: (show: boolean) => void;
    showMatchNotification: boolean;
    setShowMatchNotification: (show: boolean) => void;
    showCustomQuestionInput: boolean;
    setShowCustomQuestionInput: (show: boolean) => void;
    pendingPinPosition: { x: number; y: number } | null;
    setPendingPinPosition: (pos: { x: number; y: number } | null) => void;

    // Heatmap Popover
    showHeatmapPopover: boolean;
    setShowHeatmapPopover: (show: boolean) => void;
    heatmapPopoverPosition: { x: number; y: number; screenX: number; screenY: number } | null;
    setHeatmapPopoverPosition: (pos: { x: number; y: number; screenX: number; screenY: number } | null) => void;
    nearbyItems: { pins: NearbyPin[]; questions: NearbyQuestion[] } | null;
    setNearbyItems: (items: { pins: NearbyPin[]; questions: NearbyQuestion[] } | null) => void;

    // Similar Pins Notification
    similarPinsNotification: SimilarPinsNotification | null;
    setSimilarPinsNotification: (notification: SimilarPinsNotification | null) => void;

    // Pin Ride Notification (ピンに乗っかられた通知 - ピン作成者向け)
    pinRideNotification: PinRideNotification | null;
    setPinRideNotification: (notification: PinRideNotification | null) => void;

    // Pin Became Question Notification (ピンが質問になった通知 - 乗っかった人向け)
    pinBecameQuestionNotification: PinBecameQuestionNotification | null;
    setPinBecameQuestionNotification: (notification: PinBecameQuestionNotification | null) => void;
}

// 「他の人も興味があります」通知
export interface SimilarPinsNotification {
    pinId: string;
    slideNumber: number;
    tagId: number;
    tagName: string;
    similarCount: number;
    x: number;
    y: number;
    message: string;
}

// ポップオーバー用の型
export interface NearbyPin {
    id: string;
    tagId: number;
    tagName: string;
    contributorCount: number;
    x: number;
    y: number;
}

export interface NearbyQuestion {
    id: string;
    content: string;
    contributorCount: number;
    x: number;
    y: number;
}

export const useAppStore = create<AppState>((set) => ({
    // Session
    sessionId: null,
    setSessionId: (id) => set({ sessionId: id }),
    isSessionActive: true,
    setSessionActive: (active) => set({ isSessionActive: active }),

    // SlideSet
    slideSetId: null,
    setSlideSetId: (id) => set({ slideSetId: id }),

    // User
    userId: null,
    setUserId: (id) => set({ userId: id }),

    // Slides
    currentSlide: 1,
    totalSlides: 1,
    slideAspectRatio: 16 / 9, // Default to 16:9
    setCurrentSlide: (slide) => set({ currentSlide: slide }),
    setTotalSlides: (total) => set({ totalSlides: total }),
    setSlideAspectRatio: (ratio) => set({ slideAspectRatio: ratio }),

    // Pins
    pins: [],
    addPin: (pin) => set((state) => ({ pins: [...state.pins, pin] })),
    removePin: (pinId) => set((state) => ({
        pins: state.pins.filter(p => p.id !== pinId)
    })),
    updatePinTags: (pinId, tags) => set((state) => ({
        pins: state.pins.map(p => p.id === pinId ? { ...p, tags } : p)
    })),
    updatePinType: (pinId, type) => set((state) => ({
        pins: state.pins.map(p => p.id === pinId ? { ...p, type } : p)
    })),

    // Tags
    availableTags: [],
    setAvailableTags: (tags) => set({ availableTags: tags }),

    // Selected pin
    selectedPinId: null,
    setSelectedPinId: (id) => set({ selectedPinId: id }),

    // Matches
    matches: [],
    addMatch: (match) => set((state) => ({ matches: [...state.matches, match] })),
    clearMatches: () => set({ matches: [] }),

    // High Five
    highFiveState: null,
    setHighFiveState: (state) => set({ highFiveState: state }),
    showHighFiveAnimation: false,
    setShowHighFiveAnimation: (show) => set({ showHighFiveAnimation: show }),
    highFiveAnimationData: null,
    setHighFiveAnimationData: (data) => set({ highFiveAnimationData: data }),
    completedClusterIds: [],
    addCompletedClusterId: (id) => set((state) => ({
        completedClusterIds: state.completedClusterIds.includes(id)
            ? state.completedClusterIds
            : [...state.completedClusterIds, id],
    })),

    // Question Creation
    showQuestionCreation: false,
    setShowQuestionCreation: (show) => set({ showQuestionCreation: show }),
    questionCandidates: [],
    setQuestionCandidates: (candidates) => set({ questionCandidates: candidates }),
    questionCreationContext: null,
    setQuestionCreationContext: (ctx) => set({ questionCreationContext: ctx }),

    // Questions
    questions: [],
    addQuestion: (question) => set((state) => {
        // Prevent duplicates
        if (state.questions.some(q => q.id === question.id)) {
            return state;
        }
        return {
            questions: [...state.questions, question],
            questionListVersion: state.questionListVersion + 1,
        };
    }),
    updateQuestionContributorCount: (questionId, contributorCount) => set((state) => ({
        questions: state.questions.map(q =>
            q.id === questionId ? { ...q, contributorCount } : q
        ),
        questionListVersion: state.questionListVersion + 1,
    })),
    questionListVersion: 0,
    incrementQuestionListVersion: () => set((state) => ({
        questionListVersion: state.questionListVersion + 1,
    })),
    commentListVersion: 0,
    incrementCommentListVersion: () => set((state) => ({
        commentListVersion: state.commentListVersion + 1,
    })),
    selectedQuestion: null,
    setSelectedQuestion: (question) => set({ selectedQuestion: question }),

    // Regions
    regions: [],
    setRegions: (regions) => set({ regions }),
    addRegion: (region) => set((state) => ({ regions: [...state.regions, region] })),
    removeRegion: (regionId) => set((state) => ({
        regions: state.regions.filter(r => r.id !== regionId)
    })),

    // Presenter mode
    isPresenterMode: false,
    setPresenterMode: (mode) => set({ isPresenterMode: mode }),

    // Heatmap
    heatmapPoints: {},
    setHeatmapPoints: (slideNumber, points) => set((state) => ({
        heatmapPoints: { ...state.heatmapPoints, [slideNumber]: points }
    })),

    // Interest Heatmap
    interestHeatmapPoints: {},
    setInterestHeatmapPoints: (slideNumber, points) => set((state) => ({
        interestHeatmapPoints: { ...state.interestHeatmapPoints, [slideNumber]: points }
    })),
    showInterestHeatmap: false,
    toggleInterestHeatmap: () => set((state) => ({ showInterestHeatmap: !state.showInterestHeatmap })),

    // UI state
    isAwaitingTagSelection: false,
    setAwaitingTagSelection: (value) => set({ isAwaitingTagSelection: value }),
    showTagSelector: false,
    setShowTagSelector: (show) => set({ showTagSelector: show }),
    showMatchNotification: false,
    setShowMatchNotification: (show) => set({ showMatchNotification: show }),
    showCustomQuestionInput: false,
    setShowCustomQuestionInput: (show) => set({ showCustomQuestionInput: show }),
    pendingPinPosition: null,
    setPendingPinPosition: (pos) => set({ pendingPinPosition: pos }),

    // Heatmap Popover
    showHeatmapPopover: false,
    setShowHeatmapPopover: (show) => set({ showHeatmapPopover: show }),
    heatmapPopoverPosition: null,
    setHeatmapPopoverPosition: (pos) => set({ heatmapPopoverPosition: pos }),
    nearbyItems: null,
    setNearbyItems: (items) => set({ nearbyItems: items }),

    // Similar Pins Notification
    similarPinsNotification: null,
    setSimilarPinsNotification: (notification) => set({ similarPinsNotification: notification }),

    // Pin Ride Notification
    pinRideNotification: null,
    setPinRideNotification: (notification) => set({ pinRideNotification: notification }),

    // Pin Became Question Notification
    pinBecameQuestionNotification: null,
    setPinBecameQuestionNotification: (notification) => set({ pinBecameQuestionNotification: notification }),
}));
