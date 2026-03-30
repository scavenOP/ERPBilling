window.razorpayInterop = {
    openCheckout: function (dotNetRef, options) {
        var rzp = new Razorpay({
            key: options.key,
            amount: options.amount,
            currency: options.currency || "INR",
            name: options.name,
            description: options.description,
            order_id: options.orderId || "",
            prefill: {
                name: options.prefillName || "",
                email: options.prefillEmail || "",
                contact: options.prefillContact || ""
            },
            notes: options.notes || {},
            theme: {
                color: options.themeColor || "#1261a0"
            },
            method: options.method || {},
            handler: function (response) {
                dotNetRef.invokeMethodAsync("OnPaymentSuccess",
                    response.razorpay_payment_id || "",
                    response.razorpay_order_id || "",
                    response.razorpay_signature || ""
                );
            },
            modal: {
                ondismiss: function () {
                    dotNetRef.invokeMethodAsync("OnPaymentDismissed");
                },
                escape: true,
                animation: true,
                backdropclose: false
            }
        });

        rzp.on("payment.failed", function (response) {
            dotNetRef.invokeMethodAsync("OnPaymentFailed",
                response.error.code || "",
                response.error.description || "",
                response.error.reason || ""
            );
        });

        rzp.open();
    }
};
