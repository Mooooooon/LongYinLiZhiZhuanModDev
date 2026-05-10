using UnityEngine;

namespace ExpMultiplierMod;

public partial class Plugin
{
    private const float MiddleMouseAutoClickInterval = 0.055f;
    private float _middleMouseAutoClickTimer;
    private bool _middleMouseAutoClickNeedsUp;
    private int _middleMouseAutoClickDownFrame = -1;
    private int _middleMouseAutoClickUpFrame = -1;
    private int _middleMouseAutoClickHoldFrame = -1;

    private void UpdateMiddleMouseAutoClick()
    {
        if (!MiddleMouseAutoClickEnabled.Value || !Input.GetMouseButton(2) || IsMouseOverWindow())
        {
            ResetMiddleMouseAutoClick();
            return;
        }

        if (_middleMouseAutoClickNeedsUp)
        {
            _middleMouseAutoClickUpFrame = Time.frameCount;
            _middleMouseAutoClickNeedsUp = false;
            _middleMouseAutoClickTimer = MiddleMouseAutoClickInterval;
            return;
        }

        _middleMouseAutoClickTimer -= Time.unscaledDeltaTime;
        if (_middleMouseAutoClickTimer > 0f)
            return;

        _middleMouseAutoClickDownFrame = Time.frameCount;
        _middleMouseAutoClickHoldFrame = Time.frameCount;
        _middleMouseAutoClickNeedsUp = true;
    }

    private void ResetMiddleMouseAutoClick()
    {
        _middleMouseAutoClickTimer = 0f;
        _middleMouseAutoClickNeedsUp = false;
        _middleMouseAutoClickDownFrame = -1;
        _middleMouseAutoClickUpFrame = -1;
        _middleMouseAutoClickHoldFrame = -1;
    }

    public bool IsMiddleMouseAutoClickHeld()
    {
        return _middleMouseAutoClickHoldFrame == Time.frameCount;
    }

    public bool IsMiddleMouseAutoClickDown()
    {
        return _middleMouseAutoClickDownFrame == Time.frameCount;
    }

    public bool IsMiddleMouseAutoClickUp()
    {
        return _middleMouseAutoClickUpFrame == Time.frameCount;
    }
}
