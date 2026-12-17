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
        if(state!=null)sensitivity=state.getInt("sensitivity",20);
        web = new WebView(this);
        setContentView(web);
        applyThemeMode(getPreferences(0).getString("mode","system"));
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
                if (url.startsWith("spark://export/")) {
                    int value;
                    try { value=Integer.parseInt(req.getUrl().getLastPathSegment()); }
                    catch(NumberFormatException e){return true;}
                    if(value<5 || value>100)return true;
                    sensitivity=value;
                    try {
                        startActivityForResult(new Intent(Intent.ACTION_CREATE_DOCUMENT)
                            .addCategory(Intent.CATEGORY_OPENABLE).setType("application/octet-stream")
                            .putExtra(Intent.EXTRA_TITLE,"Spark3.cfg"), 8);
                    } catch(RuntimeException e){w.evaluateJavascript("notice('error')",null);}
                } else if (url.equals("spark://launch")) {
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
        web.addJavascriptInterface(new Object(){
            @JavascriptInterface public void theme(String mode){
                if(!"light".equals(mode) && !"dark".equals(mode) && !"system".equals(mode))return;
                runOnUiThread(()->{
                    getPreferences(0).edit().putString("mode",mode).apply();
                    applyThemeMode(mode);
                });
            }
        },"SparkTheme");
        web.loadUrl("file:///android_asset/index.html#android");
    }
    private int sensitivity=20;
    private void applyThemeMode(String mode){
        boolean light="light".equals(mode)||("system".equals(mode)&&
            (getResources().getConfiguration().uiMode & 48)==16);
        int color=light?0xfff8f6fc:0xff050506;
        web.setBackgroundColor(color);
        getWindow().setStatusBarColor(color);
        getWindow().setNavigationBarColor(color);
        getWindow().getDecorView().setSystemUiVisibility(light?8192|16:0);
    }
    @Override protected void onSaveInstanceState(Bundle state){
        state.putInt("sensitivity",sensitivity);
        super.onSaveInstanceState(state);
    }
    @Override protected void onActivityResult(int request, int result, Intent data) {
        super.onActivityResult(request,result,data);
        if(request==8 && result==RESULT_OK && data!=null && data.getData()!=null){
            try(java.io.InputStream input=getAssets().open("Spark3.cfg");
                java.io.OutputStream out=getContentResolver().openOutputStream(data.getData(),"wt")){
                org.json.JSONObject cfg=new org.json.JSONObject(new java.util.Scanner(input,"UTF-8").useDelimiter("\\A").next());
                cfg.getJSONArray("ControlSchemes").getJSONObject(0).getJSONArray("GameControls")
                    .getJSONObject(1).put("Sensitivity",sensitivity/100.0);
                out.write(cfg.toString(2).getBytes("UTF-8"));
                web.evaluateJavascript("savedProfile()",null);
            }catch(Exception e){web.evaluateJavascript("notice('error')",null);}
            return;
        }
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
