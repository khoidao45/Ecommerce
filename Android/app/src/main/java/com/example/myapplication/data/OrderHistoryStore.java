package com.example.myapplication.data;

import android.content.Context;
import android.content.SharedPreferences;

import com.example.myapplication.core.AppConstants;
import com.example.myapplication.model.HistoryItem;
import com.google.gson.Gson;
import com.google.gson.reflect.TypeToken;

import java.lang.reflect.Type;
import java.util.ArrayList;
import java.util.List;

public class OrderHistoryStore {
    private final SharedPreferences sharedPreferences;
    private final Gson gson;

    public OrderHistoryStore(Context context) {
        sharedPreferences = context.getSharedPreferences(AppConstants.PREFS_NAME, Context.MODE_PRIVATE);
        gson = new Gson();
    }

    public List<HistoryItem> getAll() {
        String json = sharedPreferences.getString(AppConstants.KEY_ORDER_HISTORY, "[]");
        Type type = new TypeToken<List<HistoryItem>>() {}.getType();
        List<HistoryItem> items = gson.fromJson(json, type);
        return items == null ? new ArrayList<>() : items;
    }

    public void saveOrUpdate(HistoryItem item) {
        List<HistoryItem> all = getAll();
        int existingIndex = -1;
        for (int i = 0; i < all.size(); i++) {
            if (all.get(i).orderId.equalsIgnoreCase(item.orderId)) {
                existingIndex = i;
                break;
            }
        }
        if (existingIndex >= 0) {
            all.set(existingIndex, item);
        } else {
            all.add(0, item);
        }

        sharedPreferences.edit().putString(AppConstants.KEY_ORDER_HISTORY, gson.toJson(all)).apply();
    }
}
