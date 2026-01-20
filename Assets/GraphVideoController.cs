using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;
using UnityEngine.EventSystems;

public class GraphVideoController : MonoBehaviour, IPointerClickHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    [Header("Dependencies")]
    public VideoPlayer videoPlayer;

    private RectTransform graphRect;

    [Header("Optional Visualization")]
    public RectTransform timeMarker;

    // ⭐ ADDED: グラフのデータ領域が占める幅の比率 (0.90 = 左右5%ずつ余白)
    [Tooltip("グラフのデータ描画領域の全幅に対する比率 (0.0〜1.0)")]
    public float graphPlotAreaRatio = 0.90f;

    private bool isDragging = false;
    private bool wasPlayingBeforeDrag = false;

    void Awake()
    {
        graphRect = GetComponent<RectTransform>();

        if (videoPlayer == null)
        {
            Debug.LogError("VideoPlayer is not assigned in GraphVideoController!");
        }

        // 初期化時にマーカーを非表示
        if (timeMarker != null)
        {
            timeMarker.gameObject.SetActive(false);
        }
    }

    // --- IPointerClickHandlerインターフェースの実装 (クリックイベントの処理: シークのみ) ---
    public void OnPointerClick(PointerEventData eventData)
    {
        if (!videoPlayer.isPrepared)
        {
            Debug.LogWarning("Video is not yet prepared. Please load a video first.");
            return;
        }

        Vector2 localClick;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
            graphRect, eventData.position, eventData.pressEventCamera, out localClick))
        {
            float graphWidth = graphRect.rect.width;

            // ⭐ 修正点 1: クリック位置をデータ領域の正規化座標に変換
            float plotWidth = graphWidth * graphPlotAreaRatio;
            float marginOffset = (graphWidth - plotWidth) / 2f;

            // クリックローカル座標 (localClick.x) をデータ領域の左端を 0.0、右端を 1.0 とする正規化座標に変換
            float normalizedX = (localClick.x - (-(graphWidth / 2f))) / graphWidth;

            // データ領域外のクリックを無視/クランプする場合はここに追加するロジックが必要だが、
            // ここではマーカー移動の計算にのみマージンを適用する。

            normalizedX = Mathf.Clamp01(normalizedX);

            double totalTime = videoPlayer.length;
            double targetTime = totalTime * normalizedX; // 全体の正規化時間として使用

            videoPlayer.time = targetTime;

            // クリックでシークしたら、マーカーが表示されていなければ表示する
            if (timeMarker != null && !timeMarker.gameObject.activeSelf)
            {
                timeMarker.gameObject.SetActive(true);
            }

            // ⭐ マージンを考慮した位置にマーカーを更新
            UpdateMarkerPosition(normalizedX);
        }
    }

    // ⭐ IBeginDragHandler の実装: ドラッグ開始時
    public void OnBeginDrag(PointerEventData eventData)
    {
        if (!videoPlayer.isPrepared) return;

        wasPlayingBeforeDrag = videoPlayer.isPlaying;
        videoPlayer.Pause();

        isDragging = true;

        if (timeMarker != null && !timeMarker.gameObject.activeSelf)
        {
            timeMarker.gameObject.SetActive(true);
        }

        UpdateSeekTime(eventData);
    }

    // ⭐ IDragHandler の実装: ドラッグ中
    public void OnDrag(PointerEventData eventData)
    {
        if (!videoPlayer.isPrepared) return;

        UpdateSeekTime(eventData);
    }

    // ⭐ IEndDragHandler の実装: ドラッグ終了時
    public void OnEndDrag(PointerEventData eventData)
    {
        if (!videoPlayer.isPrepared) return;

        isDragging = false;

        if (wasPlayingBeforeDrag)
        {
            videoPlayer.Play();
        }
    }

    // --- シーク処理と正規化されたマーカー位置更新を共通化 ---
    private void UpdateSeekTime(PointerEventData eventData)
    {
        Vector2 localPos;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
            graphRect, eventData.position, eventData.pressEventCamera, out localPos))
        {
            float graphWidth = graphRect.rect.width;

            // localPos.x (-width/2 ～ +width/2) を正規化時間 (0.0 ～ 1.0) に変換
            float normalizedX = (localPos.x / graphWidth) + 0.5f;
            normalizedX = Mathf.Clamp01(normalizedX);

            double targetTime = videoPlayer.length * normalizedX;
            videoPlayer.time = targetTime;

            UpdateMarkerPosition(normalizedX);
        }
    }

    // マーカーの位置更新ロジックを分離
    private void UpdateMarkerPosition(float normalizedTime)
    {
        if (timeMarker == null) return;

        float graphWidth = graphRect.rect.width;

        // ⭐ 修正点 2: マージンを考慮した位置計算
        float plotWidth = graphWidth * graphPlotAreaRatio;      // 実際にデータが描画される幅
        float marginOffset = (graphWidth - plotWidth) / 2f;     // 片側の余白

        // マーカーの絶対的な移動範囲を plotWidth に限定し、左マージン分シフトさせる
        float markerPositionX = (normalizedTime * plotWidth) - (graphWidth / 2f);

        // ローカル座標 (-width/2 から始まる) にマージンを足すことで、プロット開始位置に移動
        markerPositionX += marginOffset;

        timeMarker.localPosition = new Vector3(markerPositionX, timeMarker.localPosition.y, timeMarker.localPosition.z);
    }

    // TogglePlayPause メソッド
    public void TogglePlayPause()
    {
        if (!videoPlayer.isPrepared) return;

        if (videoPlayer.isPlaying)
        {
            videoPlayer.Pause();
        }
        else
        {
            videoPlayer.Play();
        }
    }

    // ⭐ マーカーをリセットし、非表示にするメソッド
    public void ResetMarker()
    {
        if (timeMarker != null && graphRect != null)
        {
            float graphWidth = graphRect.rect.width;

            // ⭐ 修正点 3: マージンを考慮した左端の位置計算
            float plotWidth = graphWidth * graphPlotAreaRatio;
            float marginOffset = (graphWidth - plotWidth) / 2f;

            // 位置をグラフの左端 (-graphWidth / 2 + marginOffset) に設定
            float positionX = -(graphWidth / 2f) + marginOffset;

            timeMarker.localPosition = new Vector3(positionX, timeMarker.localPosition.y, timeMarker.localPosition.z);

            timeMarker.gameObject.SetActive(false);
        }
    }


    // --- 再生中のマーカー移動処理 (オプション) ---
    void Update()
    {
        if (isDragging) return;

        if (videoPlayer.isPlaying && videoPlayer.isPrepared && timeMarker != null)
        {
            if (!timeMarker.gameObject.activeSelf)
            {
                timeMarker.gameObject.SetActive(true);
            }

            float normalizedTime = (float)(videoPlayer.time / videoPlayer.length);

            UpdateMarkerPosition(normalizedTime);
        }
    }
}