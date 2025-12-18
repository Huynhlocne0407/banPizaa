<script setup>
import { ref, computed, onMounted, watch } from 'vue';
import { useRouter } from 'vue-router';
import { authGetters } from '@/stores/auth';
import { useCartStore } from '@/stores/cart';
import axios from 'axios';

const router = useRouter();
const cartStore = useCartStore();
// Thay thế bằng URL backend thực tế của bạn nếu cần
const API_BASE_URL = 'https://localhost:7119'; 
const API_VOUCHER_URL = '/api/Vouchers'; 

const userId = computed(() => authGetters.user.value?.id || null);
const token = computed(() => authGetters.token.value);
const isAuthenticated = authGetters.isAuthenticated;

const cartItems = computed(() => cartStore.cartData?.cartDetails || []);
const isCartEmpty = computed(() => cartItems.value.length === 0);

const isLoading = ref(true);
const apiError = ref(null);

// --- VOUCHER & OFFCANVAS STATE ---
const activeVouchers = ref([]); // Danh sách Voucher hiển thị trong Offcanvas
const isVoucherLoading = ref(false);
const voucherApiError = ref(null);

// ĐỌC DISCOUNT VÀ VOUCHER CODE TỪ STORE
const discount = computed(() => cartStore.appliedDiscount.amount);
const appliedVoucherCode = computed(() => cartStore.appliedDiscount.voucherCode);

const shippingFee = ref(30000); 

// --- HELPER FUNCTIONS ---
const getAuthHeaders = () => {
    return token.value ? { Authorization: `Bearer ${token.value}` } : {};
};

const formatPrice = (price) => {
    if (price === undefined || price === null || isNaN(price)) return '0 ₫';
    return Number(price).toLocaleString('vi-VN') + ' ₫';
};

const formatImage = (imgPath) => {
    if (!imgPath) return "/Img/default.png";
    return imgPath.startsWith('/') ? `${API_BASE_URL}${imgPath}` : `${API_BASE_URL}/${imgPath}`;
};

// 🔑 HÀM RÚT GỌN MÃ VOUCHER
const truncateCode = (code, length = 8) => {
    if (!code) return '';
    if (code.length > length) {
        // Chỉ giữ lại length - 3 ký tự đầu và thêm '...'
        return code.substring(0, length - 3) + '...'; 
    }
    return code;
};

// --- CART ACTIONS ---

const loadCart = async () => {
    if (!isAuthenticated.value || !userId.value) {
        apiError.value = "Vui lòng đăng nhập để xem giỏ hàng.";
        isLoading.value = false;
        return;
    }
    isLoading.value = true;
    apiError.value = null;
    try {
        await cartStore.loadCart(userId.value);
    } catch (err) {
        console.error("Lỗi tải giỏ hàng:", err);
        apiError.value = "Không thể tải giỏ hàng.";
        cartStore.cartData = { cartDetails: [] };
    } finally {
        isLoading.value = false;
    }
};

const saveCartItem = async (item) => { 
    try {
        await cartStore.updateQuantity(userId.value, item.id, item.quantity);
        cartStore.clearAppliedDiscount(); 
    } catch (err) {
        console.error('Cập nhật số lượng thất bại:', err.response?.data || err.message);
        alert('Cập nhật giỏ hàng thất bại!');
        await loadCart();
    }
};
const increaseQty = async (item) => { 
    if (item.quantity < 20) { 
        item.quantity++; 
        await saveCartItem(item); 
    } 
};
const decreaseQty = async (item) => { 
    if (item.quantity > 1) { 
        item.quantity--; 
        await saveCartItem(item); 
    } 
};
const validateQuantity = async (item) => { 
    if (isNaN(item.quantity) || item.quantity < 1) item.quantity = 1;
    if (item.quantity > 20) item.quantity = 20;
    await saveCartItem(item);
};
const removeItem = async (detailId) => {
    if (!confirm("Bạn có chắc muốn xóa sản phẩm này?")) return;
    try { 
        await cartStore.removeItem(userId.value, detailId); 
        cartStore.clearAppliedDiscount(); 
    } catch (err) { 
        console.error('Xóa sản phẩm thất bại:', err); 
        alert('Xóa sản phẩm thất bại!'); 
    }
};
const clearCart = async () => {
    if (!confirm("Bạn có chắc muốn xóa toàn bộ giỏ hàng?")) return;
    try { 
        await cartStore.clearCart(userId.value); 
        cartStore.clearAppliedDiscount();
        alert('Giỏ hàng đã được xóa!'); 
    } catch (err) { 
        console.error('Xóa giỏ hàng thất bại:', err); 
        alert('Xóa giỏ hàng thất bại!'); 
    }
};

// --- TÍNH TOÁN ---
const subtotal = computed(() =>
    cartItems.value.reduce((sum, item) => sum + (item.product?.price || 0) * item.quantity, 0)
);
const totalAmount = computed(() => subtotal.value - discount.value + shippingFee.value);


// --- VOUCHER LOGIC (OFFCANVAS) ---

const fetchActiveVouchers = async () => {
    isVoucherLoading.value = true;
    voucherApiError.value = null;
    try {
        const response = await axios.get(API_VOUCHER_URL, {
            headers: getAuthHeaders()
        });
        
        // Lọc voucher còn hạn và active
        const now = new Date();
        activeVouchers.value = response.data.filter(v => 
             v.isActive && new Date(v.expiredAt) > now
        );

    } catch (error) {
        console.error("Lỗi tải voucher:", error);
        voucherApiError.value = 'Không thể tải danh sách Voucher.';
    } finally {
        isVoucherLoading.value = false;
    }
};

const getDiscountText = (voucher) => {
    const value = voucher.isPercent ? `${voucher.discountValue}%` : formatPrice(voucher.discountValue);
    const minSpend = voucher.minimumOrderValue ? ` (Đơn hàng tối thiểu ${formatPrice(voucher.minimumOrderValue)})` : '';
    return `Giảm ${value}${minSpend}`;
};

const applyVoucher = async (voucherToApply) => {
    if (subtotal.value <= 0) {
        alert("Giỏ hàng phải có sản phẩm để áp dụng mã giảm giá.");
        return;
    }

    document.getElementById('voucherOffcanvas').classList.remove('show');

    try {
        const code = voucherToApply.code;

        const response = await axios.post(`/api/Vouchers/apply`, {
            voucherCode: code,
            originalTotal: subtotal.value 
        }, { headers: getAuthHeaders() });

        const discountAmount = response.data.discountAmount;
        const vId = voucherToApply.id; 
        
        cartStore.setAppliedDiscount(discountAmount, vId, code); 
        
        alert(`Áp dụng thành công! Giảm ${formatPrice(discountAmount)}.`);

    } catch (error) {
        console.error("Lỗi áp dụng voucher:", error.response?.data);
        alert(`Áp dụng thất bại: ${error.response?.data?.message || error.message || 'Lỗi không xác định.'}`);
    }
};

const clearAppliedVoucher = () => {
    if (confirm("Bạn có chắc muốn hủy áp dụng voucher này không?")) {
        cartStore.clearAppliedDiscount();
        document.getElementById('voucherOffcanvas').classList.remove('show');
    }
}

// Hàm mở Offcanvas và tải Voucher
const openVoucherOffcanvas = () => {
    if (!isAuthenticated.value) {
        return; 
    }
    fetchActiveVouchers();
};


// --- CHECKOUT LOGIC ---
const goCheckout = async () => {
    if (isCartEmpty.value) {
        alert('Giỏ hàng trống.');
        return;
    }

    // 1. BUỘC TẢI LẠI PROFILE TỪ API (để đảm bảo địa chỉ mới nhất)
    let userProfile;
    try {
        const res = await axios.get(`${API_BASE_URL}/api/User/profile`, { 
            headers: getAuthHeaders()
        });
        userProfile = res.data;
    } catch (err) {
        console.error('Lấy profile thất bại:', err);
        alert('Không thể lấy thông tin người dùng. Vui lòng thử lại.');
        return;
    }

    // 2. Lấy địa chỉ và kiểm tra độ dài an toàn (>= 5 ký tự)
    const shippingAddress = (userProfile?.address || '').trim();
    if (!shippingAddress || shippingAddress.length < 5) {
        alert('Địa chỉ giao hàng chưa hợp lệ (tối thiểu 5 ký tự). Vui lòng kiểm tra trang Profile.');
        router.push('/profile');
        return;
    }

    // 3. Thực hiện POST Order
    try {
        const orderDto = {
            UserId: userId.value,
            OrderDetails: cartItems.value.map(item => ({
                ProductId: item.product.id,
                Quantity: item.quantity,
                UnitPrice: item.product.price
            })),
            ShippingAddress: shippingAddress,
            TotalAmount: totalAmount.value,
            DiscountAmount: discount.value,
            PaymentMethod: 'COD',
            VoucherId: cartStore.appliedDiscount.voucherId
        };
        const res = await axios.post(`/api/Order`, orderDto, {
            headers: getAuthHeaders()
        });
        alert(`Thanh toán thành công! Đơn hàng #${res.data.id} đã được tạo.`);
        
        cartStore.clearAppliedDiscount(); 
        await loadCart();
        router.push('/profile/orders');
    } catch (err) {
        console.error('Thanh toán thất bại:', err.response?.data || err.message);
        const errorMsg = err.response?.data?.message || err.message || 'Lỗi không xác định.';
        alert(`Thanh toán thất bại. ${typeof errorMsg === 'string' ? errorMsg : 'Vui lòng kiểm tra console.'}`);
    }
};

const goBack = () => router.back();

onMounted(() => loadCart());
watch(isAuthenticated, (newVal) => {
    if (newVal) loadCart();
    else cartStore.cartData = { cartDetails: [] };
});
</script>

<template>
<div class="cart-page py-5">
    <div class="container" style="max-width: 1000px;">

        <div class="header d-flex align-items-center mb-4">
            <a href="#" @click.prevent="goBack" class="back-link text-decoration-none text-dark me-4">
                <i class="bi bi-arrow-left me-2"></i> Trở lại
            </a>
            <h1 class="flex-grow-1 text-center fw-bold cart-title">Giỏ hàng của tôi</h1>
        </div>

        <div v-if="!isAuthenticated" class="alert alert-info text-center p-4">
            Vui lòng <router-link to="/login">Đăng nhập</router-link> để xem giỏ hàng và tiến hành thanh toán.
        </div>
        <div v-else-if="isLoading" class="text-center text-muted py-5">
            Đang tải giỏ hàng...
        </div>
        <div v-else-if="apiError" class="alert alert-danger text-center">
            {{ apiError }}
        </div>
        
        <div v-else class="row">

            <div class="col-lg-8">
                <div class="card shadow-sm p-4">
                    <h3 class="mb-4">Chi tiết Sản phẩm</h3>
                    
                    <div v-if="cartItems.length === 0" class="text-center py-5">
                        <h5 class="text-muted">Giỏ hàng của bạn đang trống</h5>
                    </div>
                    <div v-else>
                         <table class="table align-middle">
                            <thead>
                                <tr>
                                    <th>Sản phẩm</th>
                                    <th style="width:150px" class="text-center">Số lượng</th>
                                    <th class="text-end">Giá</th>
                                    <th class="text-end">Tổng</th>
                                    <th></th>
                                </tr>
                            </thead>
                            <tbody>
                                <tr v-for="item in cartItems" :key="item.id">
                                    <td>
                                        <div class="d-flex align-items-center">
                                            <img
                                                :src="formatImage(item.product?.imageUrl)"
                                                class="rounded"
                                                style="width: 70px; height: 70px; object-fit: cover;"
                                                :alt="item.product?.name"
                                            />
                                            <div class="ms-3">
                                                <strong>{{ item.product?.name || 'Sản phẩm không tên' }}</strong>
                                            </div>
                                        </div>
                                    </td>
                                    <td>
                                        <div class="d-flex justify-content-center align-items-center">
                                            <button class="btn btn-sm btn-outline-secondary" @click="decreaseQty(item)" :disabled="item.quantity <= 1">
                                                <i class="bi bi-dash"></i>
                                            </button>
                                            <input type="number" class="form-control text-center mx-1" style="width:50px;" v-model.number="item.quantity" @change="validateQuantity(item)" min="1" max="20" />
                                            <button class="btn btn-sm btn-outline-secondary" @click="increaseQty(item)">
                                                <i class="bi bi-plus"></i>
                                            </button>
                                        </div>
                                    </td>
                                    <td class="text-end">
                                        {{ formatPrice(item.product?.price) }}
                                    </td>
                                    <td class="text-end">
                                        <strong>{{ formatPrice(item.product?.price * item.quantity) }}</strong>
                                    </td>
                                    <td class="text-end">
                                        <button class="btn btn-sm btn-danger" @click="removeItem(item.id)">
                                            <i class="bi bi-trash"></i>
                                        </button>
                                    </td>
                                </tr>
                            </tbody>
                        </table>
                        <button class="btn btn-sm btn-outline-danger" @click="clearCart">Xóa toàn bộ giỏ hàng</button>
                    </div>
                </div>
            </div>

            <div class="col-lg-4">
                
                <h6 class="fw-bold mb-2 voucher-title-small">Chọn Mã Giảm Giá</h6>
                
                <div class="card shadow-sm mb-3 p-3 bg-white cursor-pointer voucher-box" 
                     data-bs-toggle="offcanvas" 
                     data-bs-target="#voucherOffcanvas"
                     @click="openVoucherOffcanvas">
                    <div class="d-flex justify-content-between align-items-center">
                        <span class="fw-bold">Voucher</span>
                        <i class="bi bi-chevron-right text-muted"></i>
                    </div>
                    <small class="text-info mt-1">
                        <span v-if="appliedVoucherCode">Mã **{{ appliedVoucherCode }}**: Giảm **{{ formatPrice(discount) }}**</span>
                        <span v-else>Nhấn để chọn voucher của bạn</span>
                    </small>
                </div>
                
                <div class="card shadow-sm p-4 total-summary">
                    
                    <h5 class="fw-bold mb-3">Tóm tắt đơn hàng</h5>

                    <div class="d-flex justify-content-between mb-2">
                        <span>Tạm tính ({{ cartItems.length }} sản phẩm)</span>
                        <span class="fw-bold">{{ formatPrice(subtotal) }}</span>
                    </div>

                    <div class="d-flex justify-content-between mb-2 text-success">
                        <span>Giảm giá</span>
                        <span class="fw-bold">- {{ formatPrice(discount) }}</span>
                    </div>

                    <div class="d-flex justify-content-between mb-3 text-muted">
                        <span>Phí giao hàng</span>
                        <span class="fw-bold">{{ formatPrice(shippingFee) }}</span>
                    </div>

                    <hr class="mt-0 mb-3">

                    <div class="d-flex justify-content-between align-items-center">
                        <span class="fw-bold fs-5">Tổng thanh toán</span>
                        <span class="fw-bold text-danger fs-5">{{ formatPrice(totalAmount) }}</span>
                    </div>

                    <button class="btn btn-danger btn-lg mt-4" @click="goCheckout" :disabled="isCartEmpty">
                        Thanh toán
                    </button>
                </div>
            </div>
        </div>
    </div>
    
    <div class="offcanvas offcanvas-end" tabindex="-1" id="voucherOffcanvas" aria-labelledby="voucherOffcanvasLabel">
        <div class="offcanvas-header custom-offcanvas-header bg-white border-bottom">
            
            <button type="button" class="btn btn-sm text-dark me-2 back-button-custom" data-bs-dismiss="offcanvas" aria-label="Close">
                <i class="bi bi-arrow-left fs-5"></i> 
            </button>
            
            <h5 class="offcanvas-title fw-bold flex-grow-1 text-center" id="voucherOffcanvasLabel">
                Chọn mã giảm giá
            </h5>
            
            <div style="width: 40px;"></div> 
        </div>
        <div class="offcanvas-body voucher-offcanvas-body p-3">
            <div v-if="isVoucherLoading" class="text-center py-5 text-muted">
                Đang tải Voucher...
            </div>
            <div v-else-if="voucherApiError" class="alert alert-danger">{{ voucherApiError }}</div>
            
            <div v-else-if="activeVouchers.length === 0" class="alert alert-warning text-center">
                Hiện không có mã giảm giá nào khả dụng.
            </div>
            
            <div v-else class="voucher-list">
                <div v-if="appliedVoucherCode" class="alert alert-success d-flex justify-content-between align-items-center mb-4 py-2">
                    <span class="fw-bold">Đã áp dụng: {{ appliedVoucherCode }}</span>
                    <button class="btn btn-sm btn-outline-success" @click="clearAppliedVoucher">Hủy</button>
                </div>

                <div v-for="voucher in activeVouchers" :key="voucher.id" 
                     class="voucher-item-card-offcanvas mb-3 shadow-sm"
                     :class="{ 'is-applied': appliedVoucherCode === voucher.code }">
                    
                    <div class="voucher-left">
                        <span class="voucher-type">
                            <i class="bi bi-tag-fill me-1"></i> 
                            <span :title="voucher.code">
                                {{ truncateCode(voucher.code, 8) }}
                            </span>
                        </span>
                        <small class="text-white mt-1" style="font-size: 0.75rem;">
                            HSD: {{ new Date(voucher.expiredAt).toLocaleDateString('vi-VN') }}
                        </small>
                    </div>
                    
                    <div class="voucher-center">
                        <h4 class="voucher-discount-text">
                            Giảm {{ voucher.isPercent ? voucher.discountValue + '%' : formatPrice(voucher.discountValue) }}
                        </h4>
                        <p class="voucher-condition">
                            <i class="bi bi-info-circle me-1 text-danger"></i>
                            <span v-if="voucher.minOrderValue"> Đơn hàng tối thiểu {{ formatPrice(voucher.minOrderValue) }}</span>
                            <span v-else> Bất kỳ</span>
                        </p>
                    </div>

                    <div class="voucher-right">
                        <button 
                            class="btn btn-receive" 
                            :class="{ 'btn-success': appliedVoucherCode === voucher.code }"
                            :disabled="appliedVoucherCode === voucher.code"
                            @click="applyVoucher(voucher)">
                            {{ appliedVoucherCode === voucher.code ? 'Đã áp dụng' : 'Áp dụng' }}
                        </button>
                    </div>
                </div>
                </div>
        </div>
    </div>
    </div>
</template>

<style scoped>
/* FIXES AND NEW STYLES */
.cursor-pointer {
    cursor: pointer;
}
.cart-page { background-color: #f8f8f8; min-height: 90vh; }
.cart-title { font-size: 1.8rem; }
.back-link { font-size: 1rem; }
.voucher-box { 
    border: 1px solid #D21B2A; 
    transition: all 0.2s;
}
.voucher-box:hover {
    background-color: #ffe6e6 !important;
}
.total-summary { background-color: #fff; border-radius: 8px; border: none; }
.btn-danger { background-color: #D21B2A; border-color: #D21B2A; }
.btn-secondary { background-color: #ced4da; border-color: #ced4da; color: #6c757d; }

/* 🔑 STYLE MỚI CHO TIÊU ĐỀ VOUCHER BOX */
.voucher-title-small {
    color: #495057; 
    font-size: 1rem;
    margin-top: 0.5rem; 
}

/* ============================================================= */
/* 🔑 OFFCANVAS HEADER (Mobile View) */
/* ============================================================= */
.custom-offcanvas-header {
    padding: 10px 15px;
}

.offcanvas-title { 
    color: #343a40; 
    font-size: 1.25rem;
}

.back-button-custom {
    padding: 0;
    width: 40px;
    height: 40px;
    display: flex;
    align-items: center;
    justify-content: center;
    opacity: 1; 
}

.back-button-custom::before, .back-button-custom::after {
    content: none;
}


/* ============================================================= */
/* 🔑 VOUCHER CARD STYLES (HOMEVIEW REPLICATED FOR OFFCANVAS) */
/* ============================================================= */
.voucher-offcanvas-body {
    background-color: #f8f8f8; /* Nền xám nhẹ cho body */
}

.voucher-item-card-offcanvas {
    display: flex;
    align-items: center;
    min-width: 100%; /* Chiếm hết chiều rộng của Offcanvas */
    height: 100px;
    /* Sử dụng màu gradient giống HomeView */
    background: linear-gradient(to right, #ffe6e6 0%, #ffffff 50%); 
    border: 1px solid #ffcccc;
    border-radius: 8px;
    overflow: hidden;
    box-shadow: 0 2px 5px rgba(0, 0, 0, 0.1);
}

.voucher-left {
    background-color: #ffcccc; /* Màu hồng đậm */
    color: white; /* Text HSD màu trắng */
    padding: 10px;
    height: 100%;
    display: flex;
    flex-direction: column;
    align-items: center;
    justify-content: center;
    font-size: 0.9rem;
    font-weight: 600;
    position: relative;
    /* Sử dụng clip-path để tạo hình dạng vé */
    clip-path: polygon(0 0, 85% 0, 100% 50%, 85% 100%, 0 100%); 
    width: 110px; 
}

.voucher-type {
    color: #D21B2A; /* Code/Target name */
    font-size: 1rem;
    font-weight: bold;
    white-space: nowrap;
}

.voucher-center {
    flex-grow: 1;
    padding-left: 15px;
    text-align: left;
}

.voucher-discount-text {
    font-size: 1.2rem;
    font-weight: 700;
    color: #D21B2A; /* Màu giảm giá */
    margin-bottom: 0;
    white-space: nowrap;
}

.voucher-condition {
    font-size: 0.8rem;
    color: #555;
    margin-top: 2px;
    margin-bottom: 0;
}

.voucher-right {
    padding: 0 15px;
}

.btn-receive {
    background-color: #ff4d4f; /* Màu đỏ nổi bật cho nút */
    color: white;
    font-weight: bold;
    border: none;
    padding: 8px 15px;
    border-radius: 6px;
    transition: background-color 0.2s;
    white-space: nowrap;
    font-size: 0.9rem;
}

.btn-receive:hover {
    background-color: #d93638;
}

/* Style cho trạng thái đã áp dụng */
.voucher-item-card-offcanvas.is-applied .btn-receive {
    background-color: #28a745 !important; 
    border-color: #28a745 !important;
}

.voucher-item-card-offcanvas.is-applied {
    opacity: 0.8;
}
</style>