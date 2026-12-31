using UnityEngine;

/// <summary>
/// One gate made of two flags. Set Width to open or close it, or just drag the flags:
/// Width follows along. SnowCorridor reads the flag positions.
/// </summary>
[ExecuteAlways]
[DisallowMultipleComponent]
[SelectionBase]
public class RaceGate : MonoBehaviour
{
    public Transform leftFlag;
    public Transform rightFlag;

    [Range(3f, 25f)]
    [Tooltip("Distance between the two flags in metres.")]
    public float width = 6f;

    float FlagDistance
    {
        get { return Vector3.Distance(leftFlag.localPosition, rightFlag.localPosition); }
    }

    void OnValidate()
    {
        // The slider was moved: spread the flags around their current middle.
        if (leftFlag == null || rightFlag == null || Mathf.Abs(FlagDistance - width) < 0.001f)
            return;

        Vector3 middle = (leftFlag.localPosition + rightFlag.localPosition) * 0.5f;
        Vector3 direction = rightFlag.localPosition - leftFlag.localPosition;
        direction = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector3.right;
        leftFlag.localPosition = middle - direction * (width * 0.5f);
        rightFlag.localPosition = middle + direction * (width * 0.5f);
    }

    void Update()
    {
        // A flag was dragged: keep the slider in step.
        if (!Application.isPlaying && leftFlag != null && rightFlag != null)
            width = FlagDistance;
    }
}
