using SFB;
using System;
using System.Collections;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

public class FileSelectionManager : MonoBehaviour
{
    [Header("Dependencies")]
    public VideoPlayer videoPlayer;
    public RawImage videoRawImage;
    public RawImage graphRawImage;
    public Button loadVideoButton;
    public Button loadGraphButton;
    public Button playPauseButton;
    public GraphVideoController videoController;

    // ⭐ ビデオコンテナの背景色表示層 (RawImageコンポーネント)
    public RawImage videoBackground;

    // ⭐ グラフコンテナの背景色表示層 (RawImageコンポーネント)
    public RawImage graphBackground;
    public RectTransform graphImageLayer; // グラフ画像とマーカーの親レイヤー

    // 削除ボタン
    public Button deleteVideoButton;
    public Button deleteGraphButton;

    // 初期表示テキスト (TMP_Text)
    public TMP_Text videoHintText;
    public TMP_Text graphHintText;

    [Header("Render Dependencies")]
    public RenderTexture videoRenderTexture;
    public TMP_Dropdown resolutionDropdown;


    private void Start()
    {
        // UIイベントの登録
        loadVideoButton.onClick.AddListener(OnLoadVideoClick);
        loadGraphButton.onClick.AddListener(OnLoadGraphClick);

        if (playPauseButton != null && videoController != null)
        {
            playPauseButton.onClick.AddListener(() => videoController.TogglePlayPause());
        }
        if (deleteVideoButton != null)
        {
            deleteVideoButton.onClick.AddListener(DeleteVideo);
        }
        if (deleteGraphButton != null)
        {
            deleteGraphButton.onClick.AddListener(DeleteGraph);
        }
        if (resolutionDropdown != null)
        {
            resolutionDropdown.onValueChanged.AddListener(OnResolutionChange);
        }

        // シーン開始時に初期化処理を実行
        UnloadVideo();
        DeleteGraph();
    }

    // --- ファイル選択とロード ---
    private void OnLoadVideoClick()
    {
        StartCoroutine(OpenVideoBrowserCoroutine());
    }
    private IEnumerator OpenVideoBrowserCoroutine()
    {
        yield return null;
        var extensions = new[] { new ExtensionFilter("Video Files", "mp4", "mov", "avi") };
        string[] paths = StandaloneFileBrowser.OpenFilePanel("Select Video File", "", extensions, false);
        if (paths.Length > 0 && File.Exists(paths[0])) LoadVideo(paths[0]);
    }

    private void LoadVideo(string path)
    {
        UnloadVideo();
        videoPlayer.source = VideoSource.Url;
        videoPlayer.url = path;
        videoPlayer.Prepare();

        // ⭐ ロード時: ビデオ層を表示し、背景層とテキストを非表示にする
        if (videoRawImage != null) videoRawImage.gameObject.SetActive(true);
        if (videoBackground != null) videoBackground.gameObject.SetActive(false);
        if (videoHintText != null) videoHintText.gameObject.SetActive(false);
    }

    // ⭐ 動画のリソースを解放するメソッド (破棄機能)
    public void UnloadVideo()
    {
        if (videoPlayer != null)
        {
            videoPlayer.Stop();
            videoPlayer.url = string.Empty;
            videoPlayer.source = VideoSource.Url;

            if (videoRenderTexture != null)
            {
                RenderTexture.active = videoRenderTexture;
                GL.Clear(true, true, Color.black);
                RenderTexture.active = null;
            }

            // ⭐ アンロード時: ビデオテクスチャ表示を無効化し、背景層とテキストを再表示
            if (videoRawImage != null) videoRawImage.gameObject.SetActive(false);
            if (videoBackground != null) videoBackground.gameObject.SetActive(true);
            if (videoRawImage != null) videoRawImage.color = Color.white;
        }
    }

    // ⭐ 動画の削除ボタンクリック時の処理
    public void DeleteVideo()
    {
        UnloadVideo();
        if (videoController != null)
        {
            videoController.ResetMarker();
        }
        if (videoHintText != null)
        {
            videoHintText.gameObject.SetActive(true);
        }
    }

    // --- グラフのロード/削除 ---
    private void OnLoadGraphClick()
    {
        StartCoroutine(OpenGraphBrowserCoroutine());
    }
    private IEnumerator OpenGraphBrowserCoroutine()
    {
        yield return null;
        var extensions = new[] { new ExtensionFilter("Image Files", "png", "jpg", "jpeg") };
        string[] paths = StandaloneFileBrowser.OpenFilePanel("Select Graph Image", "", extensions, false);
        if (paths.Length > 0 && File.Exists(paths[0])) LoadGraph(paths[0]);
    }

    private void LoadGraph(string path)
    {
        try
        {
            DeleteGraph();
            byte[] fileData = File.ReadAllBytes(path);
            Texture2D texture = new Texture2D(2, 2);

            if (texture.LoadImage(fileData))
            {
                // ⭐ 強制リサイズ処理を実行
                Texture2D resizedTexture = ResizeTexture(texture);

                if (graphRawImage != null)
                {
                    graphRawImage.color = Color.white;
                    graphRawImage.texture = resizedTexture;
                    graphRawImage.SetNativeSize();
                }

                // ⭐ ロード時: イメージ層を表示し、背景層とテキストを非表示にする
                if (graphImageLayer != null) graphImageLayer.gameObject.SetActive(true);
                if (graphBackground != null) graphBackground.gameObject.SetActive(false);
                if (graphHintText != null) graphHintText.gameObject.SetActive(false);
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError("Failed to load image: " + e.Message);
        }
    }

    // ⭐ グラフ画像強制リサイズ用メソッド
    private Texture2D ResizeTexture(Texture2D originalTexture)
    {
        int targetWidth = 960;
        int targetHeight = 540;

        if (originalTexture.width != targetWidth || originalTexture.height != targetHeight)
        {
            RenderTexture rt = new RenderTexture(targetWidth, targetHeight, 24);
            RenderTexture.active = rt;
            Graphics.Blit(originalTexture, rt);

            Texture2D newTexture = new Texture2D(targetWidth, targetHeight);
            newTexture.ReadPixels(new Rect(0, 0, targetWidth, targetHeight), 0, 0);
            newTexture.Apply();

            Destroy(originalTexture);

            RenderTexture.active = null;
            rt.Release();
            Destroy(rt);

            return newTexture;
        }
        return originalTexture;
    }

    // ⭐ グラフの削除ボタンクリック時の処理
    public void DeleteGraph()
    {
        if (graphRawImage != null && graphRawImage.texture != null)
        {
            Texture2D oldTexture = graphRawImage.texture as Texture2D;
            if (oldTexture != null) Destroy(oldTexture);
            graphRawImage.texture = null;
        }

        // ⭐ 削除時: イメージ層を非表示にし、背景層とテキストを再表示
        if (graphImageLayer != null) graphImageLayer.gameObject.SetActive(false);
        if (graphBackground != null) graphBackground.gameObject.SetActive(true);
        if (graphHintText != null) graphHintText.gameObject.SetActive(true);
    }

    // --- その他 ---
    private void OnDestroy()
    {
        UnloadVideo();
        DeleteGraph();
    }

    private void OnResolutionChange(int index)
    {
        // Vector2Int のデフォルト値で初期化する
        Vector2Int newResolution = new Vector2Int(0, 0);
        // ... (解像度設定ロジックは省略) ...
        switch (index)
        {
            case 0: newResolution = new Vector2Int(1920, 1080); break;
            case 1: new Vector2Int(1280, 720); break;
            case 2: newResolution = new Vector2Int(960, 540); break;
            case 3: newResolution = new Vector2Int(640, 360); break;
            default: return;
        }

        if (videoRenderTexture != null)
        {
            videoRenderTexture.Release();
            videoRenderTexture.width = newResolution.x;
            videoRenderTexture.height = newResolution.y;
            videoRenderTexture.Create();
            if (videoPlayer.isPlaying)
            {
                videoPlayer.time = videoPlayer.time;
                videoPlayer.Play();
            }
        }
    }
}