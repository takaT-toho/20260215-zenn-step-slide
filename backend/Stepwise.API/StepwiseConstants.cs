namespace Stepwise.API;

public static class StepwiseConstants
{
    /// <summary>
    /// 類似ピン検出の半径 (スライド寸法の%)。
    /// AssignTag時の「他の人も興味があります」通知に使用。
    /// </summary>
    public const float SimilarPinRadius = 7.5f;

    /// <summary>
    /// クラスタマッチングの許容範囲 (スライド寸法の%)。
    /// CheckForMatch時のクラスタ作成判定に使用。
    /// </summary>
    public const float MatchingTolerance = 15.0f;

    /// <summary>
    /// 付近アイテム取得のデフォルト半径 (スライド寸法の%)。
    /// ヒートマップポイントクリック時の GetNearbyItems に使用。
    /// </summary>
    public const float NearbyItemsRadius = 7.5f;

    /// <summary>
    /// ヒートマップのグリッドセルサイズ (スライド寸法の%)。
    /// </summary>
    public const float HeatmapCellSize = 5f;

    /// <summary>
    /// ヒートマップの位置グルーピング許容範囲 (スライド寸法の%)。
    /// 気になるマークの集約に使用。
    /// </summary>
    public const float HeatmapGroupingTolerance = 15.0f;

    /// <summary>
    /// ハイタッチリクエストのタイムアウト（秒）。
    /// 相手がこの時間内に応答しない場合、リクエストは期限切れになる。
    /// </summary>
    public const int HighFiveTimeoutSeconds = 60;
}
