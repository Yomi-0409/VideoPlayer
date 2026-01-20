using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Video;

public class VideoPlayerClickHandler : MonoBehaviour, IPointerClickHandler
{
    [Header("Dependencies")]
    public VideoPlayer videoPlayer;
    public GraphVideoController graphController;

    private bool isPrepared = false;

    private void Start()
    {
        if (videoPlayer != null) videoPlayer.prepareCompleted += OnVideoPrepared;
    }

    private void OnVideoPrepared(VideoPlayer vp)
    {
        isPrepared = true;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (videoPlayer == null || !isPrepared) return;

        if (graphController != null)
        {
            graphController.TogglePlayPause();
        }
        else
        {
            if (videoPlayer.isPlaying) videoPlayer.Pause();
            else videoPlayer.Play();
        }
    }

    private void OnDestroy()
    {
        if (videoPlayer != null) videoPlayer.prepareCompleted -= OnVideoPrepared;
    }
}