package com.example.myapplication.ui;

import android.content.Intent;
import android.os.Bundle;
import android.os.Handler;
import android.os.Looper;
import android.webkit.WebChromeClient;
import android.webkit.WebView;
import android.webkit.WebViewClient;
import android.widget.TextView;

import androidx.appcompat.app.AppCompatActivity;

import com.example.myapplication.R;
import com.example.myapplication.data.OrderHistoryStore;
import com.example.myapplication.model.HistoryItem;
import com.example.myapplication.model.OrderModels;
import com.example.myapplication.model.ResponseDto;
import com.example.myapplication.network.ApiClient;

import java.util.List;

import retrofit2.Call;
import retrofit2.Callback;
import retrofit2.Response;

public class PayOsWebViewActivity extends AppCompatActivity {
    private long orderCode;
    private String orderId;
    private TextView tvPaymentStatus;
    private Handler pollHandler;
    private Runnable pollRunnable;
    private OrderHistoryStore historyStore;

    @Override
    protected void onCreate(Bundle savedInstanceState) {
        super.onCreate(savedInstanceState);
        setContentView(R.layout.activity_payos_webview);

        WebView webView = findViewById(R.id.webViewPayos);
        tvPaymentStatus = findViewById(R.id.tvPaymentStatus);
        historyStore = new OrderHistoryStore(this);

        orderCode = getIntent().getLongExtra("orderCode", 0L);
        orderId = getIntent().getStringExtra("orderId");
        String checkoutUrl = getIntent().getStringExtra("checkoutUrl");

        webView.getSettings().setJavaScriptEnabled(true);
        webView.setWebViewClient(new WebViewClient());
        webView.setWebChromeClient(new WebChromeClient());

        if (checkoutUrl != null && !checkoutUrl.isEmpty()) {
            webView.loadUrl(checkoutUrl);
        }

        startPollingStatus();
    }

    private void startPollingStatus() {
        pollHandler = new Handler(Looper.getMainLooper());
        pollRunnable = new Runnable() {
            @Override
            public void run() {
                checkPaymentStatus();
                pollHandler.postDelayed(this, 5000);
            }
        };
        pollHandler.postDelayed(pollRunnable, 3000);
    }

    private void checkPaymentStatus() {
        if (orderCode <= 0) {
            return;
        }

        ApiClient.getApiService(this).getPaymentStatus(orderCode).enqueue(new Callback<ResponseDto<OrderModels.PaymentStatusData>>() {
            @Override
            public void onResponse(Call<ResponseDto<OrderModels.PaymentStatusData>> call, Response<ResponseDto<OrderModels.PaymentStatusData>> response) {
                ResponseDto<OrderModels.PaymentStatusData> body = response.body();
                if (response.isSuccessful() && body != null && body.isSuccess && body.data != null) {
                    String txStatus = body.data.txStatus == null ? "" : body.data.txStatus;
                    String orderStatus = body.data.orderStatus == null ? "" : body.data.orderStatus;
                    tvPaymentStatus.setText("PayOS: " + body.data.payosStatus + " | Tx: " + txStatus + " | Order: " + orderStatus);

                    if ("Paid".equalsIgnoreCase(txStatus) || "Paid".equalsIgnoreCase(orderStatus)) {
                        updateHistoryStatus("Paid");
                        openHistoryAndFinish();
                    } else if ("Cancelled".equalsIgnoreCase(txStatus) || "Failed".equalsIgnoreCase(txStatus)) {
                        updateHistoryStatus(txStatus);
                    }
                }
            }

            @Override
            public void onFailure(Call<ResponseDto<OrderModels.PaymentStatusData>> call, Throwable t) {
                tvPaymentStatus.setText("Checking status... " + t.getMessage());
            }
        });
    }

    private void updateHistoryStatus(String newStatus) {
        List<HistoryItem> all = historyStore.getAll();
        for (HistoryItem item : all) {
            if (item.orderId.equalsIgnoreCase(orderId)) {
                item.status = newStatus;
                historyStore.saveOrUpdate(item);
                return;
            }
        }
    }

    private void openHistoryAndFinish() {
        stopPolling();
        Intent intent = new Intent(this, HistoryActivity.class);
        intent.addFlags(Intent.FLAG_ACTIVITY_CLEAR_TOP | Intent.FLAG_ACTIVITY_NEW_TASK);
        startActivity(intent);
        finish();
    }

    private void stopPolling() {
        if (pollHandler != null && pollRunnable != null) {
            pollHandler.removeCallbacks(pollRunnable);
        }
    }

    @Override
    protected void onDestroy() {
        super.onDestroy();
        stopPolling();
    }
}
