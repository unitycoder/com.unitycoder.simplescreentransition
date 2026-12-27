using System.Collections;
using UnityEngine;
using UnityCoder.SimpleScreenTransition;

public sealed class TransitionExample : MonoBehaviour
{
    [SerializeField] private ScreenTransition transition;
    [SerializeField] private GameObject firstView;
    [SerializeField] private GameObject secondView;

    // Connect these methods to UI buttons or call them from your own scripts.
    public void CoverAndSwitch()
    {
        if (transition == null) return;
        transition.target = TransitionTarget.Color;
        transition.CoverAndReveal(SwitchViews);
    }

    public void CrossfadeAndSwitch()
    {
        if (transition != null) StartCoroutine(CaptureAndSwitch());
    }

    private IEnumerator CaptureAndSwitch()
    {
        transition.SetProgress(0);
        transition.CaptureCurrentFrame();
        float deadline = Time.realtimeSinceStartup+2;
        while (!transition.HasCapture && Time.realtimeSinceStartup < deadline)
            yield return null;
        if (!transition.HasCapture)
        {
            Debug.LogWarning("No frame was captured. Check the renderer feature or source texture.");
            yield break;
        }
        SwitchViews();
        transition.RevealFromCapture();
    }

    private void SwitchViews()
    {
        bool showSecond = secondView != null && !secondView.activeSelf;
        if (firstView != null) firstView.SetActive(!showSecond);
        if (secondView != null) secondView.SetActive(showSecond);
    }
}
