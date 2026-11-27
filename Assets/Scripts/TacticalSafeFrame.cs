using UnityEngine;

[RequireComponent(typeof(RectTransform))]
public sealed class TacticalSafeFrame : MonoBehaviour
{
    private void OnEnable() => Fit();
    private void OnRectTransformDimensionsChange() => Fit();

    private void Fit()
    {
        var frame = (RectTransform)transform;
        if (!(frame.parent is RectTransform viewport))
            return;

        float scale = Mathf.Min(viewport.rect.width / 1920f, viewport.rect.height / 1080f);
        frame.localScale = new Vector3(scale, scale, 1f);
    }
}
