package com.gabaliosden.files;

import android.app.Activity;
import android.app.Fragment;
import android.content.ClipData;
import android.content.ContentResolver;
import android.content.ContentValues;
import android.content.Context;
import android.content.Intent;
import android.net.Uri;
import android.os.Build;
import android.os.Bundle;
import android.os.Environment;
import android.provider.MediaStore;

import java.io.ByteArrayOutputStream;
import java.io.File;
import java.io.FileOutputStream;
import java.io.InputStream;
import java.io.OutputStream;
import java.nio.charset.StandardCharsets;

/**
 * The system's own file dialogs and share sheet for the game (AndroidDevice.cs).
 * They need no permission: the player picks the one file, and the picture goes
 * through the shared Pictures folder. Nothing runs without a tap in the game.
 */
public final class HouseFiles extends Fragment {
    /** The game's side: called once for each request, from the app's main thread. */
    public interface Answer {
        void onAnswer(int call, int result, String text);
    }

    // DeviceResult in DeviceFiles.cs.
    private static final int FAILED = 0;
    private static final int CANCELLED = 1;
    private static final int DONE = 2;
    private static final int SHARED = 3;

    private static final int OPEN = 1;
    private static final int SAVE = 2;

    /** No house comes near this size: a film chosen by mistake is not read into memory. */
    private static final int LARGEST = 32 * 1024 * 1024;

    private static Answer answer;
    private static int call;
    private static byte[] toSave;

    private Intent request;
    private int kind;

    /** Asks for one text file and reads it. */
    public static void openText(final Activity activity, final int number, final Answer to) {
        Intent intent = new Intent(Intent.ACTION_OPEN_DOCUMENT);
        intent.addCategory(Intent.CATEGORY_OPENABLE);
        intent.setType("*/*"); // some file apps do not call a .txt file "text/plain"
        ask(activity, number, to, intent, OPEN, null);
    }

    /** Asks where to save a text and writes it there. */
    public static void saveText(final Activity activity, final int number, final String name, final String text, final Answer to) {
        Intent intent = new Intent(Intent.ACTION_CREATE_DOCUMENT);
        intent.addCategory(Intent.CATEGORY_OPENABLE);
        intent.setType("text/plain");
        intent.putExtra(Intent.EXTRA_TITLE, name);
        ask(activity, number, to, intent, SAVE, text.getBytes(StandardCharsets.UTF_8));
    }

    private static void ask(final Activity activity, final int number, final Answer to, final Intent intent, final int kind, final byte[] bytes) {
        activity.runOnUiThread(new Runnable() {
            @Override
            public void run() {
                try {
                    answer = to;
                    call = number;
                    toSave = bytes;
                    HouseFiles fragment = new HouseFiles();
                    fragment.request = intent;
                    fragment.kind = kind;
                    activity.getFragmentManager().beginTransaction().add(fragment, "HouseFiles").commitAllowingStateLoss();
                } catch (RuntimeException e) {
                    to.onAnswer(number, FAILED, "");
                }
            }
        });
    }

    @Override
    public void onCreate(Bundle state) {
        super.onCreate(state);
        if (request == null) {
            // The system ended the app behind its dialog and brought it back: nobody waits for this answer any more.
            leave();
            return;
        }
        try {
            startActivityForResult(request, kind);
        } catch (RuntimeException e) {
            finish(FAILED, "");
        }
    }

    @Override
    public void onActivityResult(int code, int result, Intent data) {
        super.onActivityResult(code, result, data);
        Uri uri = result == Activity.RESULT_OK && data != null ? data.getData() : null;
        if (uri == null) {
            finish(CANCELLED, "");
            return;
        }
        ContentResolver files = getActivity().getContentResolver();
        try {
            if (code == OPEN) {
                finish(DONE, read(files, uri));
            } else {
                // "wt": a shorter text over a longer file leaves nothing of the old one behind.
                try (OutputStream out = files.openOutputStream(uri, "wt")) {
                    out.write(toSave);
                }
                finish(DONE, "");
            }
        } catch (Exception e) {
            finish(FAILED, "");
        }
    }

    private static String read(ContentResolver files, Uri uri) throws Exception {
        try (InputStream in = files.openInputStream(uri)) {
            ByteArrayOutputStream all = new ByteArrayOutputStream();
            byte[] part = new byte[16 * 1024];
            int count;
            while ((count = in.read(part)) > 0) {
                all.write(part, 0, count);
                if (all.size() > LARGEST) return "";
            }
            return new String(all.toByteArray(), StandardCharsets.UTF_8);
        }
    }

    private void finish(int result, String text) {
        Answer to = answer;
        answer = null;
        toSave = null;
        leave();
        if (to != null) to.onAnswer(call, result, text);
    }

    private void leave() {
        try {
            getFragmentManager().beginTransaction().remove(this).commitAllowingStateLoss();
        } catch (RuntimeException ignored) {
            // The activity is already going away.
        }
    }

    /**
     * Shows the share sheet with a picture. Android 10 and later keep the
     * picture in Pictures and share it from there. Before that no app may
     * write there without a permission, so the picture stays in the app's own
     * folder and the answer says where.
     */
    public static void sendPicture(final Activity activity, final int number, final String name, final byte[] jpg, final String title, final Answer to) {
        activity.runOnUiThread(new Runnable() {
            @Override
            public void run() {
                try {
                    if (Build.VERSION.SDK_INT < Build.VERSION_CODES.Q) {
                        File file = new File(activity.getExternalFilesDir(Environment.DIRECTORY_PICTURES), name);
                        try (OutputStream out = new FileOutputStream(file)) {
                            out.write(jpg);
                        }
                        to.onAnswer(number, DONE, file.getAbsolutePath());
                        return;
                    }
                    Uri uri = keep(activity, name, jpg);
                    Intent send = new Intent(Intent.ACTION_SEND);
                    send.setType("image/jpeg");
                    send.putExtra(Intent.EXTRA_STREAM, uri);
                    send.setClipData(ClipData.newRawUri(name, uri));
                    send.addFlags(Intent.FLAG_GRANT_READ_URI_PERMISSION);
                    activity.startActivity(Intent.createChooser(send, title));
                    to.onAnswer(number, SHARED, "Pictures");
                } catch (Exception e) {
                    to.onAnswer(number, FAILED, "");
                }
            }
        });
    }

    private static Uri keep(Context context, String name, byte[] jpg) throws Exception {
        ContentResolver files = context.getContentResolver();
        ContentValues about = new ContentValues();
        about.put(MediaStore.MediaColumns.DISPLAY_NAME, name);
        about.put(MediaStore.MediaColumns.MIME_TYPE, "image/jpeg");
        about.put(MediaStore.MediaColumns.RELATIVE_PATH, Environment.DIRECTORY_PICTURES + "/Gabalio's Den");
        Uri uri = files.insert(MediaStore.Images.Media.EXTERNAL_CONTENT_URI, about);
        try (OutputStream out = files.openOutputStream(uri)) {
            out.write(jpg);
        }
        return uri;
    }
}
