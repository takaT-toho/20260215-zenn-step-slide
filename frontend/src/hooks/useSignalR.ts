import { useEffect, useCallback, useState } from 'react';
import * as signalR from '@microsoft/signalr';
import { useAppStore } from '../store/useAppStore';

const HUB_URL = import.meta.env.VITE_HUB_URL || 'http://localhost:5000/hub';

// Singleton connection management
let globalConnection: signalR.HubConnection | null = null;
let connectionUserId: string | null = null;
let isConnecting = false;

export const useSignalR = () => {
    const [isConnected, setIsConnected] = useState(false);
    const { sessionId, userId } = useAppStore();

    useEffect(() => {
        if (!userId) return;

        // If already connected with same user, just update state
        if (globalConnection && connectionUserId === userId && globalConnection.state === signalR.HubConnectionState.Connected) {
            setIsConnected(true);
            return;
        }

        // Prevent multiple simultaneous connection attempts
        if (isConnecting) return;

        // If connected with different user, stop old connection
        if (globalConnection && connectionUserId !== userId) {
            globalConnection.stop();
            globalConnection = null;
            connectionUserId = null;
        }

        // Create new connection
        isConnecting = true;
        const connection = new signalR.HubConnectionBuilder()
            .withUrl(`${HUB_URL}?userId=${userId}`)
            .withAutomaticReconnect()
            .configureLogging(signalR.LogLevel.Information)
            .build();

        // Event handlers
        connection.on('PinCreated', (pin) => {
            const state = useAppStore.getState();
            state.addPin(pin);
            // スライドクリックからのピン作成の場合のみTagSelectorを開く
            if (state.isAwaitingTagSelection) {
                state.setSelectedPinId(pin.id);
                state.setShowTagSelector(true);
                state.setAwaitingTagSelection(false);
            }
        });

        connection.on('TagAssigned', ({ pinId, tagId }: { pinId: string; tagId: number }) => {
            const state = useAppStore.getState();
            const tag = state.availableTags.find(t => t.id === tagId);
            if (tag) {
                const pin = state.pins.find(p => p.id === pinId);
                const currentTags = pin?.tags || [];
                // Add tag if not already present
                if (!currentTags.some(t => t.id === tagId)) {
                    state.updatePinTags(pinId, [...currentTags, tag]);
                }
            }
        });

        // 「他の人も興味があります」通知
        connection.on('SimilarPinsFound', (notification: {
            pinId: string;
            slideNumber: number;
            tagId: number;
            tagName: string;
            similarCount: number;
            x: number;
            y: number;
            message: string;
        }) => {
            useAppStore.getState().setSimilarPinsNotification(notification);
        });

        connection.on('MatchFound', (match) => {
            const state = useAppStore.getState();
            // セッショングループ全体にブロードキャストされるため、自分が対象か確認
            if (match.participantUserIds && !match.participantUserIds.includes(state.userId)) {
                return;
            }
            // 既にハイタッチ済みのクラスタは通知を抑制
            if (state.completedClusterIds.includes(match.clusterId)) {
                return;
            }
            state.addMatch(match);
            state.setShowMatchNotification(true);
        });

        // ハイタッチ待機中
        connection.on('HighFiveRequested', (data: { requestId: string; clusterId: string; expiresAt: string }) => {
            useAppStore.getState().setHighFiveState({
                requestId: data.requestId,
                clusterId: data.clusterId,
                expiresAt: data.expiresAt,
                status: 'waiting',
            });
        });

        // ハイタッチ成立
        connection.on('HighFiveCompleted', (data: { clusterId: string; pairedUserIds: string[]; slideNumber: number; tagName: string; centerX: number; centerY: number; isGroupJoin?: boolean; groupCount?: number }) => {
            const state = useAppStore.getState();
            // 自分が対象か確認
            if (!data.pairedUserIds.includes(state.userId || '')) {
                return;
            }
            state.setHighFiveState(null);
            state.setShowMatchNotification(false);
            state.addCompletedClusterId(data.clusterId);
            state.setHighFiveAnimationData(data);
            state.setShowHighFiveAnimation(true);
        });

        // ハイタッチグループ更新（3人目以降参加時のカウンター更新、ポップアップなし）
        connection.on('HighFiveGroupUpdated', (_data: { clusterId: string; groupCount: number }) => {
            // 静かなカウンター更新のみ。必要に応じてUI拡張可能。
        });

        // ハイタッチ期限切れ
        connection.on('HighFiveExpired', (data: { requestId: string; userId: string; clusterId: string }) => {
            const state = useAppStore.getState();
            if (state.highFiveState?.requestId === data.requestId) {
                state.setHighFiveState({
                    ...state.highFiveState,
                    status: 'expired',
                });
            }
        });

        // LLM質問候補生成
        connection.on('QuestionCandidatesGenerated', (data: { candidates: Array<{ question: string; intent: string }>; slideNumber: number; tagId: number }) => {
            useAppStore.getState().setQuestionCandidates(data.candidates);
        });

        connection.on('ParticipantCountUpdated', () => {
            // Participant count update - can be used for UI if needed
        });

        connection.on('QuestionPosted', (question) => {
            useAppStore.getState().addQuestion(question);
        });

        // 質問の更新（乗っかり時）
        connection.on('QuestionUpdated', ({ id, contributorCount }: { id: string; contributorCount: number }) => {
            useAppStore.getState().updateQuestionContributorCount(id, contributorCount);
        });

        // ピンに誰かが乗っかった通知（ピン作成者向け）
        connection.on('PinRiddenOn', (data: {
            tagName: string;
            slideNumber: number;
            x: number;
            y: number;
            targetUserId: string;
            riderCount: number;
        }) => {
            const state = useAppStore.getState();
            if (state.userId !== data.targetUserId) return;
            state.setPinRideNotification({
                tagName: data.tagName,
                slideNumber: data.slideNumber,
                riderCount: data.riderCount,
                message: `あなたのピン「${data.tagName}」に誰かが乗っかりました！（${data.riderCount}人が興味あり）`
            });
        });

        // ピンが質問になった通知（乗っかった人向け）
        connection.on('PinBecameQuestion', (data: {
            questionId: string;
            content: string;
            tagName: string;
            slideNumber: number;
            x: number;
            y: number;
            targetUserIds: string[];
            contributorCount: number;
        }) => {
            const state = useAppStore.getState();
            if (!data.targetUserIds.includes(state.userId || '')) return;
            state.setPinBecameQuestionNotification({
                questionId: data.questionId,
                content: data.content,
                tagName: data.tagName,
                slideNumber: data.slideNumber,
                contributorCount: data.contributorCount,
                message: `あなたが乗っかったピン「${data.tagName}」が質問になりました！`
            });
        });

        // 付近のピン・質問の結果
        connection.on('NearbyItemsResult', (data: { pins: Array<{ id: string; tagId: number; tagName: string; contributorCount: number; x: number; y: number }>; questions: Array<{ id: string; content: string; contributorCount: number; x: number; y: number }> }) => {
            useAppStore.getState().setNearbyItems(data);
        });

        // 乗っかり成功
        connection.on('JoinedQuestion', ({ questionId, contributorCount }: { questionId: string; contributorCount: number }) => {
            console.log('Joined question:', questionId, 'count:', contributorCount);
            // ポップオーバーを閉じる
            const state = useAppStore.getState();
            state.setShowHeatmapPopover(false);
            state.setNearbyItems(null);
        });

        connection.on('CommentAdded', () => {
            useAppStore.getState().incrementCommentListVersion();
        });

        // 質問いいね更新（他ユーザーの操作をリアルタイム反映）
        connection.on('QuestionLiked', () => {
            useAppStore.getState().incrementQuestionListVersion();
        });

        // コメントいいね更新（他ユーザーの操作をリアルタイム反映）
        connection.on('CommentLiked', () => {
            useAppStore.getState().incrementCommentListVersion();
        });

        // 質問回答済み更新（プレゼンターの操作をリアルタイム反映）
        connection.on('QuestionAnswered', () => {
            useAppStore.getState().incrementQuestionListVersion();
        });

        // ピン削除通知
        connection.on('PinDeleted', ({ pinId }: { pinId: string }) => {
            useAppStore.getState().removePin(pinId);
        });

        // 気になるマーク関連
        connection.on('AttentionMarkCreated', (mark) => {
            const state = useAppStore.getState();
            state.addPin({ ...mark, type: 'attention' });
        });

        connection.on('HeatmapUpdated', ({ slideNumber, points }: { slideNumber: number; points: Array<{ x: number; y: number; count: number; intensity: number }> }) => {
            useAppStore.getState().setHeatmapPoints(slideNumber, points);
        });

        // 興味ヒートマップ（他ユーザーのピン・質問位置）
        connection.on('InterestHeatmapUpdated', ({ slideNumber, points }: { slideNumber: number; points: Array<{ x: number; y: number; count: number; intensity: number }> }) => {
            useAppStore.getState().setInterestHeatmapPoints(slideNumber, points);
        });

        connection.on('AttentionConverted', ({ id }: { id: string }) => {
            const state = useAppStore.getState();
            state.updatePinType(id, 'question');
            // 変換後、タグ選択画面を表示
            state.setSelectedPinId(id);
            state.setShowTagSelector(true);
        });

        connection.on('SessionInfo', (data: { totalSlides: number; hasSlides: boolean; slideAspectRatio: number; currentSlide?: number; isActive?: boolean }) => {
            console.log('SessionInfo received:', data);
            const state = useAppStore.getState();
            state.setTotalSlides(data.totalSlides);
            if (data.slideAspectRatio && data.slideAspectRatio > 0) {
                state.setSlideAspectRatio(data.slideAspectRatio);
            }
            if (data.currentSlide && data.currentSlide > 0) {
                state.setCurrentSlide(data.currentSlide);
            }
            if (data.isActive !== undefined) {
                state.setSessionActive(data.isActive);
            }
        });

        // Session status changed (ended/restarted)
        connection.on('SessionStatusChanged', (data: { isActive: boolean }) => {
            console.log('SessionStatusChanged received:', data);
            useAppStore.getState().setSessionActive(data.isActive);
        });

        // プレゼンターがスライドを変更したときに聴衆に通知
        connection.on('SlideChanged', (data: { slideNumber: number }) => {
            console.log('SlideChanged received:', data);
            const state = useAppStore.getState();
            // 聴衆モードの場合のみプレゼンターに追従
            if (!state.isPresenterMode) {
                state.setCurrentSlide(data.slideNumber);
            }
        });

        connection.on('Error', (message: string) => {
            console.error('SignalR Error:', message);
        });

        // Connection state handlers
        connection.onclose(() => {
            setIsConnected(false);
        });

        connection.onreconnecting(() => {
            setIsConnected(false);
        });

        connection.onreconnected(() => {
            setIsConnected(true);
            const currentSessionId = useAppStore.getState().sessionId;
            if (currentSessionId) {
                connection.invoke('JoinSession', currentSessionId);
            }
        });

        connection.start()
            .then(() => {
                globalConnection = connection;
                connectionUserId = userId;
                isConnecting = false;
                setIsConnected(true);

                const currentSessionId = useAppStore.getState().sessionId;
                if (currentSessionId) {
                    connection.invoke('JoinSession', currentSessionId);
                }
            })
            .catch(() => {
                isConnecting = false;
                setIsConnected(false);
            });

        // No cleanup - connection is managed globally
        // eslint-disable-next-line react-hooks/exhaustive-deps
    }, [userId]);

    // Session join/leave when sessionId changes
    useEffect(() => {
        if (globalConnection && sessionId && isConnected) {
            globalConnection.invoke('JoinSession', sessionId);
        }
    }, [sessionId, isConnected]);

    // Methods
    const pinSlide = useCallback(async (slideNumber: number, x: number, y: number) => {
        if (!globalConnection || !sessionId) return;
        await globalConnection.invoke('PinSlide', sessionId, slideNumber, x, y);
    }, [sessionId]);

    // ピンを削除（キャンセル時など）
    const deletePin = useCallback(async (pinId: string) => {
        if (!globalConnection || !sessionId) return;
        await globalConnection.invoke('DeletePin', sessionId, pinId);
    }, [sessionId]);

    const assignTag = useCallback(async (pinId: string, tagId: number) => {
        if (!globalConnection) return;
        await globalConnection.invoke('AssignTag', pinId, tagId);
    }, []);

    // ハイタッチリクエスト
    const requestHighFive = useCallback(async (clusterId: string) => {
        if (!globalConnection) return;
        await globalConnection.invoke('RequestHighFive', clusterId);
    }, []);

    // LLM質問候補生成
    const generateQuestionCandidates = useCallback(async (slideNumber: number, tagId: number, regionName?: string) => {
        if (!globalConnection || !sessionId) return;
        await globalConnection.invoke('GenerateQuestionCandidates', sessionId, slideNumber, tagId, regionName ?? null);
    }, [sessionId]);

    // ピンから質問を作成
    const createQuestionFromPin = useCallback(async (slideNumber: number, x: number, y: number, content: string, tagId: number) => {
        if (!globalConnection || !sessionId) return;
        await globalConnection.invoke('CreateQuestionFromPin', sessionId, slideNumber, x, y, content, tagId);
    }, [sessionId]);

    // 気になるマークを作成
    const createAttentionMark = useCallback(async (slideNumber: number, x: number, y: number) => {
        if (!globalConnection || !sessionId) return;
        await globalConnection.invoke('CreateAttentionMark', sessionId, slideNumber, x, y);
    }, [sessionId]);

    // その他（自由記述）で直接質問を投稿
    const createCustomQuestion = useCallback(async (slideNumber: number, x: number, y: number, content: string) => {
        if (!globalConnection || !sessionId) return;
        await globalConnection.invoke('CreateCustomQuestion', sessionId, slideNumber, x, y, content);
    }, [sessionId]);

    // 気になるマークを質問ピンに変換
    const convertAttentionToQuestion = useCallback(async (pinId: string) => {
        if (!globalConnection) return;
        await globalConnection.invoke('ConvertAttentionToQuestion', pinId);
    }, []);

    // タグ付きで即座に質問を投稿（1人でも投稿可能）
    const postQuestionDirect = useCallback(async (slideNumber: number, x: number, y: number, tagId: number, content: string) => {
        if (!globalConnection || !sessionId) return;
        await globalConnection.invoke('PostQuestionDirect', sessionId, slideNumber, x, y, tagId, content);
    }, [sessionId]);

    // 付近のピン・質問を取得
    const getNearbyItems = useCallback(async (slideNumber: number, x: number, y: number) => {
        if (!globalConnection || !sessionId) return;
        await globalConnection.invoke('GetNearbyItems', sessionId, slideNumber, x, y);
    }, [sessionId]);

    // 質問に乗っかる
    const joinQuestion = useCallback(async (questionId: string) => {
        if (!globalConnection || !sessionId) return;
        await globalConnection.invoke('JoinQuestion', sessionId, questionId);
    }, [sessionId]);

    // ピンに乗っかる（軽量 - 質問は作成しない）
    const joinPin = useCallback(async (slideNumber: number, x: number, y: number, tagId: number) => {
        if (!globalConnection || !sessionId) return;
        await globalConnection.invoke('JoinPin', sessionId, slideNumber, x, y, tagId);
    }, [sessionId]);

    // ピンに乗っかって投稿
    const joinPinAndPost = useCallback(async (slideNumber: number, x: number, y: number, tagId: number, content: string) => {
        if (!globalConnection || !sessionId) return;
        await globalConnection.invoke('JoinPinAndPost', sessionId, slideNumber, x, y, tagId, content);
    }, [sessionId]);

    // プレゼンターがスライドを変更（聴衆に同期）
    const changeSlide = useCallback(async (slideNumber: number) => {
        if (!globalConnection || !sessionId) return;
        await globalConnection.invoke('ChangeSlide', sessionId, slideNumber);
    }, [sessionId]);

    return {
        isConnected,
        pinSlide,
        deletePin,
        assignTag,
        requestHighFive,
        generateQuestionCandidates,
        createQuestionFromPin,
        createAttentionMark,
        createCustomQuestion,
        convertAttentionToQuestion,
        postQuestionDirect,
        getNearbyItems,
        joinQuestion,
        joinPin,
        joinPinAndPost,
        changeSlide,
    };
};
