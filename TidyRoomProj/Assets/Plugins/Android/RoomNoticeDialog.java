package com.tidyroom;

import android.app.Activity;
import android.app.AlertDialog;
import android.graphics.Color;
import android.text.SpannableString;
import android.text.Spanned;
import android.text.method.LinkMovementMethod;
import android.text.style.ClickableSpan;
import android.view.View;
import android.widget.TextView;
import com.unity3d.player.UnityPlayer;

public final class RoomNoticeDialog {
    private RoomNoticeDialog() {}

    public static void show(Activity activity, String receiver, String title, String body,
                            String terms, String privacy, String agree) {
        activity.runOnUiThread(() -> {
            SpannableString message = new SpannableString(body);
            addLink(message, terms, receiver, "terms");
            addLink(message, privacy, receiver, "privacy");
            AlertDialog dialog = new AlertDialog.Builder(activity, android.R.style.Theme_Material_Light_Dialog_Alert)
                .setTitle(title)
                .setMessage(message)
                .setCancelable(false)
                .setPositiveButton(agree, (window, button) ->
                    UnityPlayer.UnitySendMessage(receiver, "AcceptNotice", ""))
                .show();
            TextView label = dialog.findViewById(android.R.id.message);
            label.setTextSize(14);
            label.setLinkTextColor(Color.rgb(0, 122, 255));
            label.setMovementMethod(LinkMovementMethod.getInstance());
        });
    }

    private static void addLink(SpannableString body, String label, String receiver, String key) {
        int start = body.toString().indexOf(label);
        if (start < 0 || label.isEmpty()) return;
        body.setSpan(new ClickableSpan() {
            @Override public void onClick(View view) {
                UnityPlayer.UnitySendMessage(receiver, "OpenNoticeLink", key);
            }
        }, start, start + label.length(), Spanned.SPAN_EXCLUSIVE_EXCLUSIVE);
    }
}
