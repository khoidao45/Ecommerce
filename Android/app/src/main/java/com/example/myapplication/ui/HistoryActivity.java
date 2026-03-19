package com.example.myapplication.ui;

import android.os.Bundle;
import android.view.LayoutInflater;
import android.view.View;
import android.widget.LinearLayout;
import android.widget.TextView;

import androidx.appcompat.app.AppCompatActivity;

import com.example.myapplication.R;
import com.example.myapplication.data.OrderHistoryStore;
import com.example.myapplication.model.HistoryItem;
import com.example.myapplication.util.CurrencyUtils;

import java.util.List;

public class HistoryActivity extends AppCompatActivity {
    private LinearLayout historyContainer;
    private OrderHistoryStore orderHistoryStore;

    @Override
    protected void onCreate(Bundle savedInstanceState) {
        super.onCreate(savedInstanceState);
        setContentView(R.layout.activity_history);

        historyContainer = findViewById(R.id.historyContainer);
        orderHistoryStore = new OrderHistoryStore(this);

        renderHistory();
    }

    @Override
    protected void onResume() {
        super.onResume();
        renderHistory();
    }

    private void renderHistory() {
        historyContainer.removeAllViews();
        List<HistoryItem> items = orderHistoryStore.getAll();

        if (items.isEmpty()) {
            TextView empty = new TextView(this);
            empty.setText("Chua co don hang nao");
            historyContainer.addView(empty);
            return;
        }

        LayoutInflater inflater = LayoutInflater.from(this);
        for (HistoryItem item : items) {
            View view = inflater.inflate(R.layout.item_history, historyContainer, false);
            TextView tvOrderId = view.findViewById(R.id.tvHistoryOrderId);
            TextView tvStatus = view.findViewById(R.id.tvHistoryStatus);
            TextView tvMeta = view.findViewById(R.id.tvHistoryMeta);

            tvOrderId.setText("Order: " + item.orderId);
            tvStatus.setText("Status: " + item.status);
            tvMeta.setText("Total: " + CurrencyUtils.vnd(item.totalAmount) + " | code: " + item.orderCode);

            historyContainer.addView(view);
        }
    }
}
