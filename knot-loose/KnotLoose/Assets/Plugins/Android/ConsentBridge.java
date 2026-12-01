package com.eqbbusiness.knotloose;

import android.app.Activity;
import android.provider.Settings;
import android.util.Log;

import com.google.android.ump.ConsentDebugSettings;
import com.google.android.ump.ConsentForm;
import com.google.android.ump.ConsentInformation;
import com.google.android.ump.ConsentRequestParameters;
import com.google.android.ump.FormError;
import com.google.android.ump.UserMessagingPlatform;

import java.security.MessageDigest;

/**
 * Google's User Messaging Platform (UMP), called from C# (Consent.cs). UMP is a Google-certified consent tool (IAB TCF):
 * it works out whether the player is somewhere that needs consent (the EEA, the UK, Switzerland), shows the message set
 * up in AdMob > Privacy & messaging when it is needed, and stores the answer where LevelPlay and its ad networks read it.
 * Every UMP call runs on the Android UI thread.
 */
public final class ConsentBridge {
    private static final String TAG = "KnotLoose";

    /** Implemented in C# as an AndroidJavaProxy. Called on the Android UI thread. error is null when all went well. */
    public interface Callback {
        void done(String error);
    }

    private ConsentBridge() {}

    /**
     * Refreshes the consent status and, where the player still has to answer, shows the consent message.
     * debugEea (test-tools builds only): this device is treated as being in the EEA, so testers see the message anywhere.
     */
    public static void gather(final Activity activity, final boolean debugEea, final Callback callback) {
        activity.runOnUiThread(new Runnable() {
            @Override public void run() {
                try {
                    ConsentRequestParameters.Builder params = new ConsentRequestParameters.Builder();
                    if (debugEea) {
                        params.setConsentDebugSettings(new ConsentDebugSettings.Builder(activity)
                                .setDebugGeography(ConsentDebugSettings.DebugGeography.DEBUG_GEOGRAPHY_EEA)
                                .addTestDeviceHashedId(hashedDeviceId(activity))
                                .build());
                    }
                    final ConsentInformation info = UserMessagingPlatform.getConsentInformation(activity);
                    info.requestConsentInfoUpdate(activity, params.build(),
                            new ConsentInformation.OnConsentInfoUpdateSuccessListener() {
                                @Override public void onConsentInfoUpdateSuccess() {
                                    UserMessagingPlatform.loadAndShowConsentFormIfRequired(activity,
                                            new ConsentForm.OnConsentFormDismissedListener() {
                                                @Override public void onConsentFormDismissed(FormError error) {
                                                    callback.done(describe(error));
                                                }
                                            });
                                }
                            },
                            new ConsentInformation.OnConsentInfoUpdateFailureListener() {
                                @Override public void onConsentInfoUpdateFailure(FormError error) {
                                    callback.done(describe(error));
                                }
                            });
                } catch (Throwable t) {
                    Log.w(TAG, "Consent: " + t);
                    callback.done(String.valueOf(t));
                }
            }
        });
    }

    /** True once ad requests may be made: consent was given or refused, or none is needed here. */
    public static boolean canRequestAds(Activity activity) {
        return UserMessagingPlatform.getConsentInformation(activity).canRequestAds();
    }

    /** True where the player must be able to reopen the consent message (Settings > Ad privacy choices). */
    public static boolean privacyOptionsRequired(Activity activity) {
        return UserMessagingPlatform.getConsentInformation(activity).getPrivacyOptionsRequirementStatus()
                == ConsentInformation.PrivacyOptionsRequirementStatus.REQUIRED;
    }

    /** UNKNOWN 0, NOT_REQUIRED 1, REQUIRED 2, OBTAINED 3 (for analytics). */
    public static int consentStatus(Activity activity) {
        return UserMessagingPlatform.getConsentInformation(activity).getConsentStatus();
    }

    /** Reopens the consent message so the player can change their choices. */
    public static void showPrivacyOptions(final Activity activity, final Callback callback) {
        activity.runOnUiThread(new Runnable() {
            @Override public void run() {
                try {
                    UserMessagingPlatform.showPrivacyOptionsForm(activity, new ConsentForm.OnConsentFormDismissedListener() {
                        @Override public void onConsentFormDismissed(FormError error) {
                            callback.done(describe(error));
                        }
                    });
                } catch (Throwable t) {
                    Log.w(TAG, "Consent options: " + t);
                    callback.done(String.valueOf(t));
                }
            }
        });
    }

    /** Test tools: forget the stored answer, so the consent message is shown again on the next launch. */
    public static void reset(Activity activity) {
        UserMessagingPlatform.getConsentInformation(activity).reset();
    }

    private static String describe(FormError error) {
        return error == null ? null : error.getErrorCode() + ": " + error.getMessage();
    }

    /** The ID UMP gives this device in its log ("addTestDeviceHashedId"): the upper-case MD5 of ANDROID_ID. */
    private static String hashedDeviceId(Activity activity) {
        try {
            String id = Settings.Secure.getString(activity.getContentResolver(), Settings.Secure.ANDROID_ID);
            byte[] digest = MessageDigest.getInstance("MD5").digest(String.valueOf(id).getBytes("UTF-8"));
            StringBuilder hex = new StringBuilder();
            for (byte b : digest) hex.append(String.format("%02X", b));
            return hex.toString();
        } catch (Exception e) {
            return "";
        }
    }
}
