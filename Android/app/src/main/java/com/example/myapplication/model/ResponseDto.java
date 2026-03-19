package com.example.myapplication.model;

import com.google.gson.annotations.SerializedName;

import java.util.List;

public class ResponseDto<T> {
    @SerializedName("isSuccess")
    public boolean isSuccess;

    @SerializedName("message")
    public String message;

    @SerializedName("data")
    public T data;

    @SerializedName("errors")
    public List<String> errors;
}
