using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

public class UIInput : MonoBehaviour
{
    public static UIInput Inst { get; private set; }

    public bool Enable { get; set; }

    public UnityEvent OnConfirm { get; private set; } = new UnityEvent();

    public UnityEvent OnEscape { get; private set; } = new UnityEvent();

    public UnityEvent OnSettings { get; } = new UnityEvent();

    public UnityEvent OnSelectLast { get; private set; } = new UnityEvent();

    public UnityEvent OnSelectNext { get; private set; } = new UnityEvent();

    private void Awake()
    {
        Inst = this;
    }

    private void Update()
    {
        var keyboard = Keyboard.current;
        if (!Enable || keyboard == null)
            return;

        if (keyboard.wKey.wasPressedThisFrame || keyboard.upArrowKey.wasPressedThisFrame)
            OnSelectLast.Invoke();
        else if (keyboard.sKey.wasPressedThisFrame || keyboard.downArrowKey.wasPressedThisFrame)
            OnSelectNext.Invoke();
        else if (keyboard.jKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame)
            OnConfirm.Invoke();
        else if (keyboard.oKey.wasPressedThisFrame)
            OnSettings.Invoke();
        else if (keyboard.kKey.wasPressedThisFrame)
            OnEscape.Invoke();
    }
}
