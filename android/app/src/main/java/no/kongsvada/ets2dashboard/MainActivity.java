package no.kongsvada.ets2dashboard;

import android.annotation.SuppressLint;
import android.app.Activity;
import android.app.AlertDialog;
import android.content.Context;
import android.content.Intent;
import android.content.SharedPreferences;
import android.content.pm.ActivityInfo;
import android.net.Uri;
import android.net.wifi.WifiManager;
import android.os.Build;
import android.os.Bundle;
import android.os.Handler;
import android.os.Looper;
import android.os.VibrationEffect;
import android.os.Vibrator;
import android.view.View;
import android.view.WindowInsets;
import android.view.WindowInsetsController;
import android.view.WindowManager;
import android.webkit.JavascriptInterface;
import android.webkit.WebResourceError;
import android.webkit.WebResourceRequest;
import android.webkit.WebSettings;
import android.webkit.WebView;
import android.webkit.WebViewClient;

import java.io.BufferedReader;
import java.io.InputStreamReader;
import java.net.DatagramPacket;
import java.net.DatagramSocket;
import java.net.HttpURLConnection;
import java.net.InetAddress;
import java.net.URL;
import java.nio.charset.StandardCharsets;

/**
 * Thin app around the tablet pages served by the PC program.
 * Keeps the screen on, runs full screen, finds the PC on the network and remembers the pairing.
 */
public class MainActivity extends Activity {
    private static final int DISCOVERY_PORT = 47811;
    private WebView web;
    private SharedPreferences prefs;
    private final Handler ui = new Handler(Looper.getMainLooper());
    private boolean showingError = false;
    private int failures = 0;

    @SuppressLint("SetJavaScriptEnabled")
    @Override
    protected void onCreate(Bundle savedInstanceState) {
        super.onCreate(savedInstanceState);
        // Tablets stay in landscape; phones may turn both ways (the web app has its own phone layout).
        boolean phone = getResources().getConfiguration().smallestScreenWidthDp < 600;
        setRequestedOrientation(phone ? ActivityInfo.SCREEN_ORIENTATION_FULL_USER : ActivityInfo.SCREEN_ORIENTATION_SENSOR_LANDSCAPE);
        getWindow().addFlags(WindowManager.LayoutParams.FLAG_KEEP_SCREEN_ON);
        prefs = getSharedPreferences("ets2dash", Context.MODE_PRIVATE);

        web = new WebView(this);
        WebSettings s = web.getSettings();
        s.setJavaScriptEnabled(true);
        s.setDomStorageEnabled(true);
        s.setMediaPlaybackRequiresUserGesture(false);
        s.setCacheMode(WebSettings.LOAD_NO_CACHE);
        s.setUseWideViewPort(true);
        s.setLoadWithOverviewMode(true);
        web.addJavascriptInterface(new Bridge(), "ETS2App");
        web.setWebViewClient(new WebViewClient() {
            @Override
            public void onReceivedError(WebView view, WebResourceRequest request, WebResourceError error) {
                if (request.isForMainFrame()) onLoadFailed();
            }

            @Override
            public void onPageFinished(WebView view, String url) {
                if (url != null && url.startsWith("http")) { failures = 0; showingError = false; }
            }
        });
        setContentView(web);
        hideSystemBars();

        if (!handlePairingIntent(getIntent())) start();
    }

    @Override
    protected void onNewIntent(Intent intent) {
        super.onNewIntent(intent);
        setIntent(intent);
        handlePairingIntent(intent);
    }

    @Override
    public void onWindowFocusChanged(boolean hasFocus) {
        super.onWindowFocusChanged(hasFocus);
        if (hasFocus) hideSystemBars();
    }

    @Override
    public void onBackPressed() {
        if (web.canGoBack()) web.goBack();
        // Otherwise stay in the app (kiosk-like).
    }

    /** ets2dash://pair?h=192.168.1.50&p=8787&c=123456 from the onboarding page. */
    private boolean handlePairingIntent(Intent intent) {
        Uri data = intent == null ? null : intent.getData();
        if (data == null || !"ets2dash".equals(data.getScheme())) return false;
        String h = data.getQueryParameter("h"), p = data.getQueryParameter("p"), c = data.getQueryParameter("c");
        if (h == null || p == null) return false;
        prefs.edit().putString("host", h).putString("port", p).remove("token").apply();
        web.loadUrl("http://" + h + ":" + p + "/?pair=" + (c == null ? "" : Uri.encode(c)));
        return true;
    }

    private String baseUrl() {
        String h = prefs.getString("host", null), p = prefs.getString("port", "8787");
        return h == null ? null : "http://" + h + ":" + p;
    }

    private void start() {
        String base = baseUrl();
        if (base == null) { showHelp("Leter etter PC-en på nettverket …"); discover(); return; }
        String token = prefs.getString("token", null);
        web.loadUrl(base + "/" + (token != null ? "?token=" + Uri.encode(token) : ""));
        checkForAppUpdate(base);
    }

    private void onLoadFailed() {
        failures++;
        showHelp("Får ikke kontakt med PC-en. Er PC-en på, og står ETS2_Dashboard nede ved klokka? Prøver igjen …");
        discover();
        ui.postDelayed(this::start, Math.min(15000, 3000L * failures));
    }

    private void showHelp(String message) {
        showingError = true;
        String html = "<html><body style='margin:0;background:#0f1113;color:#e8e6e1;font-family:sans-serif;display:flex;align-items:center;justify-content:center;height:100vh'>"
                + "<div style='max-width:640px;padding:24px;text-align:center'><h1 style='font-size:40px;margin:0 0 16px'>ETS2_Dashboard</h1>"
                + "<p style='font-size:22px;line-height:1.5;color:#c7ccd2'>" + message + "</p>"
                + "<p style='font-size:18px;color:#8b929b'>Første gang: høyreklikk ETS2_Dashboard-ikonet ved klokka på PC-en, velg «Par nytt nettbrett» og skann QR-koden med kameraet.</p></div></body></html>";
        web.loadDataWithBaseURL(null, html, "text/html", "utf-8", null);
    }

    /** Broadcasts "ETS2DASH?" on the local network; the PC answers with its port. */
    private void discover() {
        new Thread(() -> {
            WifiManager.MulticastLock lock = null;
            try {
                WifiManager wifi = (WifiManager) getApplicationContext().getSystemService(Context.WIFI_SERVICE);
                if (wifi != null) { lock = wifi.createMulticastLock("ets2dash"); lock.acquire(); }
                try (DatagramSocket sock = new DatagramSocket()) {
                    sock.setBroadcast(true);
                    sock.setSoTimeout(1500);
                    byte[] msg = "ETS2DASH?".getBytes(StandardCharsets.US_ASCII);
                    sock.send(new DatagramPacket(msg, msg.length, InetAddress.getByName("255.255.255.255"), DISCOVERY_PORT));
                    byte[] buf = new byte[256];
                    DatagramPacket reply = new DatagramPacket(buf, buf.length);
                    sock.receive(reply);
                    String text = new String(reply.getData(), 0, reply.getLength(), StandardCharsets.UTF_8);
                    if (text.startsWith("ETS2DASH!")) {
                        String[] parts = text.split("!");
                        String host = reply.getAddress().getHostAddress();
                        String port = parts.length > 1 ? parts[1] : "8787";
                        boolean changed = !host.equals(prefs.getString("host", "")) || !port.equals(prefs.getString("port", ""));
                        prefs.edit().putString("host", host).putString("port", port).apply();
                        if (changed || showingError) ui.post(this::start);
                    }
                }
            } catch (Exception ignored) {
            } finally {
                if (lock != null && lock.isHeld()) lock.release();
            }
        }).start();
    }

    /** Asks the PC which app version it carries; offers the update if it is newer than this one. */
    private void checkForAppUpdate(String base) {
        new Thread(() -> {
            try {
                HttpURLConnection c = (HttpURLConnection) new URL(base + "/api/apk-version").openConnection();
                c.setConnectTimeout(3000); c.setReadTimeout(3000);
                try (BufferedReader r = new BufferedReader(new InputStreamReader(c.getInputStream(), StandardCharsets.UTF_8))) {
                    String line = r.readLine();
                    int remote = line == null ? 0 : Integer.parseInt(line.trim());
                    if (remote > BuildConfig.VERSION_CODE && remote != prefs.getInt("skippedVersion", 0)) {
                        ui.post(() -> new AlertDialog.Builder(this)
                                .setTitle("Ny versjon av appen")
                                .setMessage("PC-en har en nyere versjon av ETS2_Dashboard-appen. Vil du installere den nå?")
                                .setPositiveButton("Oppdater", (d, w) -> startActivity(new Intent(Intent.ACTION_VIEW, Uri.parse(base + "/apk/ETS2_Dashboard.apk"))))
                                .setNegativeButton("Senere", (d, w) -> prefs.edit().putInt("skippedVersion", remote).apply())
                                .show());
                    }
                }
            } catch (Exception ignored) { }
        }).start();
    }

    @SuppressWarnings("deprecation")
    private void hideSystemBars() {
        if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.R) {
            WindowInsetsController c = getWindow().getInsetsController();
            if (c != null) {
                c.hide(WindowInsets.Type.statusBars() | WindowInsets.Type.navigationBars());
                c.setSystemBarsBehavior(WindowInsetsController.BEHAVIOR_SHOW_TRANSIENT_BARS_BY_SWIPE);
            }
        } else {
            getWindow().getDecorView().setSystemUiVisibility(View.SYSTEM_UI_FLAG_IMMERSIVE_STICKY | View.SYSTEM_UI_FLAG_FULLSCREEN
                    | View.SYSTEM_UI_FLAG_HIDE_NAVIGATION | View.SYSTEM_UI_FLAG_LAYOUT_STABLE
                    | View.SYSTEM_UI_FLAG_LAYOUT_HIDE_NAVIGATION | View.SYSTEM_UI_FLAG_LAYOUT_FULLSCREEN);
        }
    }

    /** Functions the web page can call as window.ETS2App.*. */
    private class Bridge {
        @JavascriptInterface
        public void vibrate(int ms) {
            Vibrator v = (Vibrator) getSystemService(Context.VIBRATOR_SERVICE);
            if (v == null) return;
            if (Build.VERSION.SDK_INT >= 26) v.vibrate(VibrationEffect.createOneShot(Math.max(1, Math.min(ms, 1000)), VibrationEffect.DEFAULT_AMPLITUDE));
        }

        @JavascriptInterface
        public void saveToken(String token) { prefs.edit().putString("token", token).apply(); }

        @JavascriptInterface
        public String model() { return Build.MANUFACTURER + " " + Build.MODEL; }

        @JavascriptInterface
        public String appVersion() { return BuildConfig.VERSION_NAME; }
    }
}
