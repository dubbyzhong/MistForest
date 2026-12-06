using System.Collections;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

public class ProgressBar : MonoBehaviour
{
    private Slider _progressBar = null!;
    private CanvasGroup _progressBarGroup = null!;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    private void Start()
    {
        _progressBar = GetComponent<Slider>();
        _progressBarGroup = GetComponent<CanvasGroup>();
        _progressBar.minValue = 0;
        _progressBar.maxValue = 1;
        _progressBar.value = 0;
        _progressBarGroup.alpha = 1;
    }

    public void SetValue(float value)
    {
        _progressBar.value = value;
    }

    public float Value()
    {
        return _progressBar.value;
    }


    // Update is called once per frame
    void Update() { }

    public async Awaitable Disappear()
    {
        const float duration = 0.5f;

        Sequence sequence = DOTween
            .Sequence()
            .Append(_progressBarGroup.DOFade(0, duration).SetEase(Ease.InOutSine))
            .SetUpdate(true)
            .SetLink(_progressBar.gameObject)
            .SetLink(_progressBarGroup.gameObject);

        await sequence.AsyncWaitForCompletion();
        _progressBar.gameObject.SetActive(false);
    }
}
