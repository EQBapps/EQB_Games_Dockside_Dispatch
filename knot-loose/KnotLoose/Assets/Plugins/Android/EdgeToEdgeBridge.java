package com.eqbbusiness.knotloose;

import android.app.Activity;
import android.util.Log;
import androidx.activity.ComponentActivity;
import androidx.activity.EdgeToEdge;

/**
 * Edge to edge on every Android version. Android 15+ already draws apps that target SDK 35+ behind the status and
 * navigation bars; androidx's EdgeToEdge.enable does the same on older versions, so the game looks the same everywhere.
 * The game draws its UI inside Screen.safeArea, and Unity's full-screen mode hides the bars. Called once at start-up
 * from C# (EdgeToEdge.cs).
 */
public final class EdgeToEdgeBridge {
    private EdgeToEdgeBridge() { }

    public static void enable(final Activity activity) {
        if (!(activity instanceof ComponentActivity)) return;
        activity.runOnUiThread(() -> {
            try {
                EdgeToEdge.enable((ComponentActivity) activity);
            } catch (Throwable t) {
                Log.w("KnotLoose", "Edge to edge: " + t);
            }
        });
    }
}
