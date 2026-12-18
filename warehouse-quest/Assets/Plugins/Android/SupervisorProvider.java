package studio.firstshift.live;

import android.content.ContentProvider;
import android.content.ContentValues;
import android.database.Cursor;
import android.net.Uri;
import android.os.Bundle;
import java.util.concurrent.atomic.AtomicReference;

/** The USB supervisor sees only the currently running shift. */
public final class SupervisorProvider extends ContentProvider {
    private static volatile String snapshot = "";
    private static final AtomicReference<String> command = new AtomicReference<>();

    private static volatile String team = "";
    private static final java.util.concurrent.ArrayBlockingQueue<String> frames =
        new java.util.concurrent.ArrayBlockingQueue<>(8);

    public static void teamPublish(String value) {
        team = value;
        if (value.isEmpty()) frames.clear();
    }
    public static String teamConsume() { return frames.poll(); }

    public static void publish(String value) { snapshot = value; }
    public static String consume() { return command.getAndSet(null); }

    @Override public boolean onCreate() { return true; }
    @Override public Bundle call(String method, String arg, Bundle extras) {
        Bundle reply = new Bundle();
        if ("read".equals(method)) reply.putString("json", snapshot);
        else if ("control".equals(method)) command.set(arg);
        else if ("team".equals(method)) reply.putString("frame",team);
        else if ("relay".equals(method) && !team.isEmpty() && arg != null && arg.length() <= 64000) {
            if (!frames.offer(arg)) { frames.poll(); frames.offer(arg); }
        }
        else throw new IllegalArgumentException("Unknown supervisor command");
        return reply;
    }

    @Override public Cursor query(Uri u, String[] p, String s, String[] a, String o) { throw new UnsupportedOperationException(); }
    @Override public String getType(Uri u) { return null; }
    @Override public Uri insert(Uri u, ContentValues v) { throw new UnsupportedOperationException(); }
    @Override public int delete(Uri u, String s, String[] a) { throw new UnsupportedOperationException(); }
    @Override public int update(Uri u, ContentValues v, String s, String[] a) { throw new UnsupportedOperationException(); }
}
