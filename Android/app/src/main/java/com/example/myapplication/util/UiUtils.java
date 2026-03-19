package com.example.myapplication.util;

import android.content.Context;
import android.widget.Toast;

import com.example.myapplication.model.ResponseDto;

public final class UiUtils {
    private UiUtils() {
    }

    public static String errorMessage(ResponseDto<?> responseDto, String fallback) {
        if (responseDto == null) {
            return fallback;
        }
        if (responseDto.message != null && !responseDto.message.trim().isEmpty()) {
            return responseDto.message;
        }
        if (responseDto.errors != null && !responseDto.errors.isEmpty()) {
            return responseDto.errors.get(0);
        }
        return fallback;
    }

    public static void toast(Context context, String message) {
        Toast.makeText(context, message, Toast.LENGTH_SHORT).show();
    }
}
