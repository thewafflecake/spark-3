package dev.spark3.companion;

import android.app.Activity;
import android.content.Intent;
import android.net.Uri;
import android.os.Bundle;
import android.webkit.*;
import android.view.WindowInsets;

public final class MainActivity extends Activity {
    private static final String GAME = "net.apex_designs.pb3";
    private ValueCallback<Uri[]> picker;
    private WebView web;

    @Override public void onCreate(Bundle state) {
        super.onCreate(state);
        web = new WebView(this);
        setContentView(web);
        web.setOnApplyWindowInsetsListener((view, insets) -> {
            view.setPadding(insets.getSystemWindowInsetLeft(), insets.getSystemWindowInsetTop(),
                insets.getSystemWindowInsetRight(), insets.getSystemWindowInsetBottom());
            return insets;
        });
        web.getSettings().setJavaScriptEnabled(true);
        web.getSettings().setDomStorageEnabled(true);
        web.getSettings().setAllowFileAccess(false);
        web.getSettings().setBlockNetworkLoads(true);
        web.setWebViewClient(new WebViewClient() {
            @Override public boolean shouldOverrideUrlLoading(WebView w, WebResourceRequest req) {
                if (!req.isForMainFrame() || !req.hasGesture()) return true;
                String url = req.getUrl().toString();
                if (url.equals("spark://launch")) {
                    Intent game = getPackageManager().getLaunchIntentForPackage(GAME);
                    if (game != null) {
                        try { startActivity(game); return true; }
                        catch (RuntimeException ignored) {}
                    }
                    w.evaluateJavascript("notice('missing')", null);
                } else if (url.equals("https://github.com/thewafflecake/spark-3/releases")) {
                    try { startActivity(new Intent(Intent.ACTION_VIEW, req.getUrl())); }
                    catch (RuntimeException e) { w.evaluateJavascript("notice('error')", null); }
                }
                return true;
            }
        });
        web.setWebChromeClient(new WebChromeClient() {
            @Override public boolean onShowFileChooser(WebView w, ValueCallback<Uri[]> cb, FileChooserParams params) {
                if (picker != null) picker.onReceiveValue(null);
                picker = cb;
                Intent i = new Intent(Intent.ACTION_OPEN_DOCUMENT).addCategory(Intent.CATEGORY_OPENABLE)
                    .setType("audio/*").putExtra(Intent.EXTRA_ALLOW_MULTIPLE,true);
                try { startActivityForResult(i, 7); }
                catch (RuntimeException e) { picker.onReceiveValue(null); picker = null; }
                return true;
            }
        });
        web.loadUrl("file:///android_asset/index.html#android");
    }
    @Override protected void onActivityResult(int request, int result, Intent data) {
        super.onActivityResult(request,result,data);
        if (request != 7 || picker == null) return;
        Uri[] files = null;
        if (result == RESULT_OK && data != null) {
            if (data.getClipData() != null) {
                files = new Uri[data.getClipData().getItemCount()];
                for(int i=0;i<files.length;i++) files[i]=data.getClipData().getItemAt(i).getUri();
            } else if (data.getData()!=null) files=new Uri[]{data.getData()};
        }
        picker.onReceiveValue(files);
        picker=null;
    }
    @Override protected void onDestroy() {
        if(picker!=null) picker.onReceiveValue(null);
        web.destroy();
        super.onDestroy();
    }
}
