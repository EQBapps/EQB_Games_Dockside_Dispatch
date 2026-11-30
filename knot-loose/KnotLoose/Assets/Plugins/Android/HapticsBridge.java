package com.eqbbusiness.knotloose;

import android.app.Activity;
import android.content.Context;
import android.os.Build;
import android.os.VibrationEffect;
import android.os.Vibrator;
import android.os.VibratorManager;
import android.util.Log;

/**
 * Haptics for Haptics.cs (1.0.0). One call per moment, each a pattern a player can feel on any phone:
 * <ul>
 * <li>TAP: Android's tuned tick (API 29+), or a short pulse.</li>
 * <li>SAIL: a crisp click as a rope comes free (or a Tie-it step is done).</li>
 * <li>WRONG: a firm double buzz for a pull that can't be made, a wet rope swelling, a wrong Tie-it lane.</li>
 * <li>FAIL: a longer double buzz when the deck jams or the hearts run out.</li>
 * <li>WIN: a heavy click (a cleared deck, a knot pulled tight).</li>
 * </ul>
 * The game used a single, very short one-shot vibration, which many phones play too weakly to notice (the Dockside
 * team felt nothing on wrong moves, 30 Nov; the same code was here). Errors are logged once, so a phone that refuses shows why in logcat.
 */
public final class HapticsBridge {
    public static final int TAP = 0, SAIL = 1, WRONG = 2, FAIL = 3, WIN = 4;
    private static Vibrator vibrator;
    private static boolean warned;

    private HapticsBridge() { }

    private static Vibrator get(Activity activity) {
        if (vibrator != null) return vibrator;
        if (Build.VERSION.SDK_INT >= 31) {
            VibratorManager vm = (VibratorManager) activity.getSystemService(Context.VIBRATOR_MANAGER_SERVICE);
            if (vm != null) vibrator = vm.getDefaultVibrator();
        }
        if (vibrator == null) vibrator = (Vibrator) activity.getSystemService(Context.VIBRATOR_SERVICE);
        return vibrator;
    }

    public static void play(Activity activity, int kind) {
        try {
            Vibrator v = get(activity);
            if (v == null || !v.hasVibrator()) return;
            boolean amp = v.hasAmplitudeControl();
            VibrationEffect effect;
            switch (kind) {
                case TAP:
                    effect = Build.VERSION.SDK_INT >= 29 ? VibrationEffect.createPredefined(VibrationEffect.EFFECT_TICK)
                                                         : VibrationEffect.createOneShot(20, amp ? 120 : VibrationEffect.DEFAULT_AMPLITUDE);
                    break;
                case SAIL:
                    effect = Build.VERSION.SDK_INT >= 29 ? VibrationEffect.createPredefined(VibrationEffect.EFFECT_CLICK)
                                                         : VibrationEffect.createOneShot(30, amp ? 160 : VibrationEffect.DEFAULT_AMPLITUDE);
                    break;
                case WRONG:
                    effect = waveform(new long[] { 0, 55, 70, 55 }, new int[] { 0, 255, 0, 255 }, amp);
                    break;
                case FAIL:
                    effect = waveform(new long[] { 0, 120, 90, 220 }, new int[] { 0, 220, 0, 255 }, amp);
                    break;
                default:
                    effect = Build.VERSION.SDK_INT >= 29 ? VibrationEffect.createPredefined(VibrationEffect.EFFECT_HEAVY_CLICK)
                                                         : VibrationEffect.createOneShot(45, amp ? 220 : VibrationEffect.DEFAULT_AMPLITUDE);
                    break;
            }
            v.vibrate(effect);
        } catch (Throwable t) {
            if (!warned) { warned = true; Log.w("KnotLoose", "Haptics: " + t); }
        }
    }

    private static VibrationEffect waveform(long[] timings, int[] amplitudes, boolean amp) {
        return amp ? VibrationEffect.createWaveform(timings, amplitudes, -1) : VibrationEffect.createWaveform(timings, -1);
    }
}
