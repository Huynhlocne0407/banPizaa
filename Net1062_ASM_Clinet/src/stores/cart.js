import { defineStore } from "pinia";
import axios from "axios";
import { authGetters } from '@/stores/auth'; 

export const useCartStore = defineStore("cart", {
    state: () => ({
        cartData: { cartDetails: [] },
        totalQuantity: 0,
        // 🔑 FIX 1: THÊM STATE ĐỂ LƯU KẾT QUẢ GIẢM GIÁ VÀ VOUCHER ID
        appliedDiscount: {
            amount: 0,
            voucherId: null,
            voucherCode: null 
        }
    }),

    actions: {
        getAuthHeaders() {
            const token = authGetters.token.value;
            return token ? { Authorization: `Bearer ${token}` } : {};
        },
        
        // 🔑 FIX 2: HÀM MỚI: Dùng để cập nhật giảm giá sau khi Apply Voucher
        setAppliedDiscount(amount, voucherId, voucherCode) {
            this.appliedDiscount.amount = amount;
            this.appliedDiscount.voucherId = voucherId;
            this.appliedDiscount.voucherCode = voucherCode;
        },

        // 🔑 FIX 3: HÀM MỚI: Reset giảm giá
        clearAppliedDiscount() {
            this.appliedDiscount.amount = 0;
            this.appliedDiscount.voucherId = null;
            this.appliedDiscount.voucherCode = null;
        },

        // --- Load cart cho user cụ thể ---
        async loadCart(userId) {
            try {
                if (!userId) {
                    this.cartData = { cartDetails: [] };
                    this.totalQuantity = 0;
                    this.clearAppliedDiscount(); // Reset discount nếu không có user
                    return;
                }

                const res = await axios.get(`/api/Carts/user/${userId}`, {
                    headers: this.getAuthHeaders()
                });

                this.cartData = res.data;
                this.totalQuantity = (res.data.cartDetails || []).reduce(
                    (sum, it) => sum + it.quantity,
                    0
                );
            } catch (err) {
                console.error("Load cart failed:", err);
                if (err.response?.status === 404) {
                    this.cartData = { cartDetails: [] };
                    this.totalQuantity = 0;
                    this.clearAppliedDiscount(); // Reset discount nếu giỏ hàng không tồn tại
                }
            }
        },

        // --- Thêm sản phẩm vào giỏ ---
        async addToCart(userId, productId, quantity = 1) {
            // 💡 LƯU Ý: Thao tác thay đổi giỏ hàng (thêm, sửa, xóa) nên reset voucher
            try {
                if (!userId) throw new Error("UserId required");

                await axios.post(
                    "/api/Carts",
                    { userId, productId, quantity },
                    {
                        headers: this.getAuthHeaders()
                    }
                );
                this.clearAppliedDiscount(); // Reset voucher
                await this.loadCart(userId);
            } catch (err) {
                console.error("Add to cart error:", err);
                throw err;
            }
        },

        // --- Update quantity ---
        async updateQuantity(userId, detailId, newQty) {
            if (newQty < 1) return;
            try {
                await axios.put(`/api/Carts/update/${detailId}?quantity=${newQty}`, null, {
                    headers: this.getAuthHeaders() 
                });
                this.clearAppliedDiscount(); // Reset voucher
                await this.loadCart(userId);
            } catch (err) {
                console.error("Update cart quantity error:", err);
            }
        },

        // --- Remove item ---
        async removeItem(userId, detailId) {
            try {
                await axios.delete(`/api/Carts/remove/${detailId}?userId=${userId}`, {
                    headers: this.getAuthHeaders() 
                });
                this.clearAppliedDiscount(); // Reset voucher
                await this.loadCart(userId);
            } catch (err) {
                console.error("Remove item error:", err);
            }
        },

        // --- Clear cart ---
        async clearCart(userId) {
            try {
                await axios.delete(`/api/Carts/clear/${userId}`, {
                    headers: this.getAuthHeaders() 
                });
                // Cập nhật state local
                this.cartData = { cartDetails: [] }; 
                this.totalQuantity = 0;
                this.clearAppliedDiscount(); // Reset voucher
            } catch (err) {
                console.error("Clear cart error:", err);
            }
        }
    }
});