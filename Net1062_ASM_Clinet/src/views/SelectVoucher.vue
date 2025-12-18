<script setup>
import { ref, onMounted, computed } from 'vue';
import axios from 'axios';
import { useRouter } from 'vue-router';
import { authGetters } from '@/stores/auth';
import { useCartStore } from '@/stores/cart'; 

const router = useRouter();
const cartStore = useCartStore();

const activeVouchers = ref([]); 
const inputVoucherCode = ref(''); 
const selectedVoucherId = ref(null);
const isLoading = ref(true);
const errorMessage = ref('');

const subtotal = computed(() => 
    cartStore.cartData.cartDetails.reduce((sum, item) => sum + (item.product?.price || 0) * item.quantity, 0)
);

// --- HELPER FUNCTIONS ---
const API_URL = '/api/Vouchers';
const API_APPLY_URL = '/api/Vouchers/apply'; 

const getAuthHeaders = () => {
    const token = authGetters.token.value;
    return token ? { Authorization: `Bearer ${token}` } : {};
};

const formatPrice = (price) => {
    if (price === undefined || price === null || isNaN(price)) return '0 ₫';
    return Number(price).toLocaleString('vi-VN') + ' ₫';
};

// 🔑 FIX 2A: THÊM HÀM formatDate BỊ THIẾU
const formatDate = (dateString) => {
    if (!dateString) return 'N/A';
    return new Date(dateString).toLocaleDateString('vi-VN');
};

const getDiscountText = (voucher) => {
    const value = voucher.isPercent ? `${voucher.discountValue}%` : formatPrice(voucher.discountValue);
    // Giả định minimumOrderValue có trong model Voucher (chưa thấy trong model của bạn)
    const minSpend = voucher.minimumOrderValue ? ` (đơn hàng tối thiểu ${formatPrice(voucher.minimumOrderValue)})` : '';
    return `Giảm ${value}${minSpend}`;
};

// --- API ACTIONS ---

const fetchActiveVouchers = async () => {
    isLoading.value = true;
    errorMessage.value = '';
    try {
        const response = await axios.get(API_URL, {
            headers: getAuthHeaders()
        });
        
        const now = new Date();
        activeVouchers.value = response.data.filter(v => 
            v.isActive && new Date(v.expiredAt) > now
        );

    } catch (error) {
        console.error("Lỗi tải voucher:", error);
        errorMessage.value = 'Không thể tải danh sách Voucher hoạt động. Vui lòng kiểm tra quyền truy cập.';
    } finally {
        isLoading.value = false;
    }
};

// 2. Áp dụng Voucher (từ danh sách hoặc nhập tay)
const applyVoucher = async (voucherToApply) => {
    if (subtotal.value <= 0) {
        alert("Giỏ hàng phải có sản phẩm để áp dụng mã giảm giá.");
        return;
    }

    let code = voucherToApply ? voucherToApply.code : inputVoucherCode.value.trim();

    if (!code) {
        alert("Vui lòng nhập Mã Voucher.");
        return;
    }
    
    try {
        const response = await axios.post(API_APPLY_URL, {
            voucherCode: code,
            originalTotal: subtotal.value 
        }, { headers: getAuthHeaders() });

        const discountAmount = response.data.discountAmount;
        
        // 🔑 FIX 2B: LƯU KẾT QUẢ GIẢM GIÁ VÀO CART STORE
        const vId = voucherToApply ? voucherToApply.id : null; 
        
        cartStore.setAppliedDiscount(discountAmount, vId, code); 
        
        alert(`Áp dụng thành công! Giảm ${formatPrice(discountAmount)}.`);

        // Điều hướng trở lại CartView
        router.push({ name: 'cart' });

    } catch (error) {
        console.error("Lỗi áp dụng voucher:", error.response?.data);
        alert(`Áp dụng thất bại: ${error.response?.data || error.message}`);
    }
};

const clearSelectedVoucher = () => {
    cartStore.clearAppliedDiscount();
    router.push({ name: 'cart' });
}

onMounted(fetchActiveVouchers);
</script>

<template>
    <div class="voucher-select-page py-5">
        <div class="container" style="max-width: 600px;">
            <div class="header d-flex align-items-center mb-4">
                <a href="#" @click.prevent="router.push({ name: 'cart' })" class="back-link text-decoration-none text-dark me-4">
                    <i class="bi bi-arrow-left me-2"></i> Trở lại
                </a>
                <h1 class="flex-grow-1 text-center fw-bold cart-title">Chọn Mã Giảm Giá</h1>
            </div>

            <div v-if="isLoading" class="text-center p-5">Đang tải Voucher...</div>
            <div v-else-if="errorMessage" class="alert alert-danger">{{ errorMessage }}</div>
            <div v-else class="card shadow-lg p-4 bg-white">

                <h5 class="fw-bold mb-3">Nhập mã giảm giá</h5>
                <div class="input-group mb-4">
                    <input type="text" class="form-control" placeholder="Mã Voucher" v-model="inputVoucherCode">
                    <button class="btn btn-primary" type="button" @click="applyVoucher(null)">Áp dụng</button>
                </div>

                <h5 class="fw-bold mb-3">Voucher hiện có</h5>

                <div v-if="activeVouchers.length === 0" class="alert alert-warning">
                    Hiện không có Voucher nào khả dụng.
                </div>
                <div v-else class="voucher-list">
                    <div v-for="voucher in activeVouchers" :key="voucher.id" 
                         class="voucher-item p-3 border rounded mb-3 d-flex justify-content-between align-items-center">
                        
                        <div>
                            <p class="fw-bold text-danger mb-1">{{ voucher.code }}</p>
                            <p class="small mb-1">{{ getDiscountText(voucher) }}</p>
                            <p class="small text-muted mb-0">Hết hạn: {{ formatDate(voucher.expiredAt) }}</p>
                        </div>

                        <button 
                            class="btn btn-sm btn-outline-success" 
                            @click="applyVoucher(voucher)">
                            Áp dụng
                        </button>
                    </div>
                </div>
                
                <button @click="clearSelectedVoucher" class="btn btn-outline-secondary mt-3">
                    <i class="bi bi-x-lg me-1"></i> Không áp dụng
                </button>
            </div>
        </div>
    </div>
</template>

<style scoped>

/* 🔑 CSS ĐỂ BIẾN THÀNH SIDE PANEL */
.voucher-side-panel {
    position: fixed;
    top: 0;
    right: 0;
    height: 100vh;
    width: 100%;
    max-width: 450px; /* Chiều rộng side panel */
    background: white;
    z-index: 1060;
    box-shadow: -5px 0 15px rgba(0, 0, 0, 0.1);
    overflow-y: auto;
    /* Hiệu ứng trượt vào (tuỳ chọn) */
    transform: translateX(0); 
    transition: transform 0.3s ease-out;
}

.back-link {
    line-height: 1; /* Căn giữa biểu tượng mũi tên */
}

.voucher-list {
    max-height: calc(100vh - 350px); /* Tối ưu chiều cao cho danh sách */
    overflow-y: auto;
}

.voucher-item {
    border-color: #ffcccc !important; /* Màu hồng nhạt cho voucher box */
    background-color: #fff0f5;
}


/* Style giữ nguyên
.voucher-select-page {
    background-color: #f8f8f8;
    min-height: 100vh;
}
.cart-title {
    font-size: 1.5rem;
}
.back-link {
    font-size: 1rem;
}
.cursor-pointer {
    cursor: pointer;
}
.voucher-item {
    border-color: #ddd !important;
}
.voucher-list {
    max-height: 60vh;
    overflow-y: auto;
} */
</style>