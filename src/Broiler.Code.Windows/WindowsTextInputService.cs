// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   19
// Annotated:        19/19
// Exempt:           10
// Human-reviewed:   0/19
// IP risk:          Low
// Security risk:    Critical
// Criteria:         18/16
// Resource impact:  7/10 max
// Unverified:       19
//
// GENERATED - DO NOT EDIT MANUALLY

using System;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Broiler.Graphics;
using Broiler.Graphics.Geometry;
using Broiler.Native.Windows;
using Broiler.Native.Windows.Input;
using Broiler.UI;

namespace Broiler.Code.Windows;

/// <summary>
/// Native IME composition, over IMM32.
///
/// The editor cannot compose text correctly without this. An IME sends
/// composition state through window messages, and a host that only handles
/// WM_CHAR sees the committed result with no composition, no candidate
/// underline, and a candidate window parked at the top-left of the screen
/// instead of at the caret.
///
/// The caret rectangle matters more than it looks: <c>ImmSetCompositionWindow</c>
/// is what puts the candidate list under the text being typed. Without it a
/// Japanese or Chinese user reads their candidates in one corner while typing in
/// another.
/// </summary>
// Hairs-AI:           Origin=AI; IP=Low; Security=Critical; Resources=7; Fingerprint=AB5D86
// Hairs-Falsified-If: a composition string is read past the end of the unmanaged buffer allocated for it
// Hairs-Human:        PENDING
[SupportedOSPlatform("windows5.0")]
internal sealed partial class WindowsTextInputService(IntPtr window) : IDisposable
{
    // Hairs-AI:           Origin=AI; IP=None; Security=High; Resources=0; Fingerprint=F569F9
    // Hairs-Falsified-If: the value differs from 0x010D, WM_IME_STARTCOMPOSITION, so the start of a composition is never reported and its characters also arrive as plain text input
    // Hairs-Human:        PENDING
    private const int WmImeStartComposition = 0x010D;
    // Hairs-AI:           Origin=AI; IP=None; Security=High; Resources=0; Fingerprint=3FF446
    // Hairs-Falsified-If: the value differs from 0x010F, WM_IME_COMPOSITION, so neither the composition nor the result string is ever read
    // Hairs-Human:        PENDING
    private const int WmImeComposition = 0x010F;
    // Hairs-AI:           Origin=AI; IP=None; Security=High; Resources=0; Fingerprint=271737
    // Hairs-Falsified-If: the value differs from 0x010E, WM_IME_ENDCOMPOSITION, so a cancelled composition leaves the window suppressing later typed characters
    // Hairs-Human:        PENDING
    private const int WmImeEndComposition = 0x010E;

    // Hairs-AI:           Origin=AI; IP=None; Security=High; Resources=0; Fingerprint=896D93
    // Hairs-Falsified-If: the value differs from 0x0008, GCS_COMPSTR, so the in-progress composition is read from another composition attribute
    // Hairs-Human:        PENDING
    private const int GcsCompStr = 0x0008;
    // Hairs-AI:           Origin=AI; IP=None; Security=High; Resources=0; Fingerprint=500793
    // Hairs-Falsified-If: the value differs from 0x0800, GCS_RESULTSTR, so a committed string is not recognised and the commit is reported as a cancellation
    // Hairs-Human:        PENDING
    private const int GcsResultStr = 0x0800;

    // Hairs-AI:           Origin=AI; IP=None; Security=Low; Resources=0; Fingerprint=387ADE
    // Hairs-Falsified-If: the value differs from 0x0002, CFS_POINT, so the IME ignores the current position and leaves the candidate window away from the caret
    // Hairs-Human:        PENDING
    private const int CfsPoint = 0x0002;

    private bool _disposed;

    /// <summary>Composition text changed. Null text means the composition ended.</summary>
    // Hairs-AI:           Origin=AI; IP=None; Security=Medium; Resources=0; Fingerprint=834B45
    // Hairs-Human:        PENDING
    public event Action<string?, bool>? CompositionChanged;

    /// <summary>
    /// Handles an IME window message. Returns true when the message was
    /// consumed, so the caller does not also let the default handler turn it
    /// into a duplicate WM_CHAR.
    /// </summary>
    // Hairs-AI:           Origin=AI; IP=Low; Security=High; Resources=7; Fingerprint=77CB51
    // Hairs-Falsified-If: a WM_IME_COMPOSITION carrying both the result and the composition flags reports the in-progress string instead of the committed one
    // Hairs-Human:        PENDING
    public bool TryHandleMessage(uint message, IntPtr wParam, IntPtr lParam)
    {
        switch (message)
        {
            case WmImeStartComposition:
                CompositionChanged?.Invoke(string.Empty, false);
                return true;

            case WmImeComposition:
            {
                long flags = lParam.ToInt64();

                // The committed result arrives on the same message as the
                // in-progress composition, and must be handled first: the
                // composition string is empty by then, so reading it first
                // would report the commit as a cancellation.
                if ((flags & GcsResultStr) != 0 && TryRead(GcsResultStr, out string committed))
                {
                    CompositionChanged?.Invoke(committed, true);
                    return true;
                }

                if ((flags & GcsCompStr) != 0 && TryRead(GcsCompStr, out string composing))
                {
                    CompositionChanged?.Invoke(composing, false);
                    return true;
                }

                return false;
            }

            case WmImeEndComposition:
                CompositionChanged?.Invoke(null, false);
                return true;

            default:
                return false;
        }
    }

    /// <summary>Places the candidate window at the caret, in client pixels.</summary>
    // Hairs-AI:           Origin=AI; IP=Low; Security=High; Resources=1; Fingerprint=4E0935
    // Hairs-Falsified-If: the input context taken by ImmGetContext is not released when ImmSetCompositionWindow fails or throws
    // Hairs-Human:        PENDING
    public void SetCaretRectangle(BRect caret)
    {
        IntPtr context = ImmNative.ImmGetContext(window);
        if (context == IntPtr.Zero)
            return;

        try
        {
            var form = new ImmNative.COMPOSITIONFORM
            {
                DwStyle = CfsPoint,
                PtCurrentPos = new WindowNative.POINT { X = (int)caret.Left, Y = (int)caret.Top },
                RcArea = new WindowNative.RECT((int)caret.Left, (int)caret.Top, (int)caret.Right, (int)caret.Bottom),
            };
            ImmNative.ImmSetCompositionWindow(context, ref form);
        }
        finally
        {
            ImmNative.ImmReleaseContext(window, context);
        }
    }

    // Hairs-AI:           Origin=AI; IP=None; Security=Low; Resources=0; Fingerprint=3A8E0A
    // Hairs-Falsified-If: a composition message handled after Dispose still reads the composition string from IMM32
    // Hairs-Human:        PENDING
    public void Dispose() => _disposed = true;

    // Hairs-AI:           Origin=AI; IP=Low; Security=Critical; Resources=7; Fingerprint=7BAD58
    // Hairs-Falsified-If: when the second ImmGetCompositionStringW call returns fewer bytes than the first, the text returned includes the uninitialised tail of the buffer
    // Hairs-Human:        PENDING
    private bool TryRead(int index, out string text)
    {
        text = string.Empty;
        if (_disposed)
            return false;

        IntPtr context = ImmNative.ImmGetContext(window);
        if (context == IntPtr.Zero)
            return false;

        try
        {
            // Called twice by design: once for the byte length, once for the
            // data. The length is in bytes and the buffer is UTF-16.
            int bytes = ImmNative.ImmGetCompositionString(context, (uint)index, IntPtr.Zero, 0);
            if (bytes <= 0)
                return false;

            IntPtr buffer = Marshal.AllocHGlobal(bytes);
            try
            {
                if (ImmNative.ImmGetCompositionString(context, (uint)index, buffer, (uint)bytes) <= 0)
                    return false;
                text = Marshal.PtrToStringUni(buffer, bytes / sizeof(char));
                return true;
            }
            finally
            {
                Marshal.FreeHGlobal(buffer);
            }
        }
        finally
        {
            ImmNative.ImmReleaseContext(window, context);
        }
    }
}
