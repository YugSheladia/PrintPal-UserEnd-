
using UnityEngine;
using UnityEngine.UIElements;


public class StretchDown_ToTarget : MonoBehaviour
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

        // Target's top-left corner.
        Vector3 targetTopWorld = targetCorners[1];

        // Convert Target position into MyRect's parent space.
        Vector3 targetTopLocal =
            ParentRect.InverseTransformPoint(targetTopWorld);

        // Get the top of the screen in world space.
        RectTransformUtility.ScreenPointToWorldPointInRectangle(
            ParentRect,
            new Vector2(Screen.width / 2f, Screen.height),
            null,
            out Vector3 screenTopWorld
        );

        // Position MyRect at the top of the screen.
        MyRect.position = screenTopWorld;

        Vector3 myTopLocal =
            ParentRect.InverseTransformPoint(MyRect.position);

        // Calculate required height.
        float requiredHeight = myTopLocal.y - targetTopLocal.y;

        MyRect.SetSizeWithCurrentAnchors(
            RectTransform.Axis.Vertical,
            Mathf.Max(0, requiredHeight)
        );
    }
}

/*Inspector settings for MyRect:
-Horizontal Anchors: Stretch
- Vertical Anchor: Top
- Pivot: (0.5, 1)
- Assign your Target in the Inspector.
*/