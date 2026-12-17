
using UnityEngine;

public class StretchUp_ToTarget : MonoBehaviour
{
    public RectTransform Target;

    private RectTransform MyRect;
    private RectTransform ParentRect;

    void Awake()
    {
        MyRect = GetComponent<RectTransform>();
        ParentRect = MyRect.parent as RectTransform;
    }

    void LateUpdate()
    {
        if (Target == null || ParentRect == null)
            return;

        Canvas.ForceUpdateCanvases();

        // Get Target's world-space corners.
        Vector3[] targetCorners = new Vector3[4];
        Target.GetWorldCorners(targetCorners);

        // Target's bottom-left corner.
        Vector3 targetBottomWorld = targetCorners[0];

        // Convert Target position into MyRect's parent space.
        Vector3 targetBottomLocal =
            ParentRect.InverseTransformPoint(targetBottomWorld);

        // Get the bottom of the screen in world space.
        RectTransformUtility.ScreenPointToWorldPointInRectangle(
            ParentRect,
            new Vector2(Screen.width / 2f, 0),
            null,
            out Vector3 screenBottomWorld
        );

        // Position MyRect at the bottom of the screen.
        MyRect.position = screenBottomWorld;

        Vector3 myBottomLocal =
            ParentRect.InverseTransformPoint(MyRect.position);

        // Calculate required height.
        float requiredHeight = targetBottomLocal.y - myBottomLocal.y;

        MyRect.SetSizeWithCurrentAnchors(
            RectTransform.Axis.Vertical,
            Mathf.Max(0, requiredHeight)
        );
    }
}


/*
Inspector settings for MyRect:
- Horizontal Anchors: Stretch
- Vertical Anchor: Bottom
- Pivot: (0.5, 0)
- Assign your Target in the Inspector.
*/