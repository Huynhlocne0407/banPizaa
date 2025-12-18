<script setup>
import { ref, onMounted, computed } from 'vue';
import axios from 'axios';
import { authGetters } from '@/stores/auth';

const vouchers = ref([]);
const isLoading = ref(true);
const errorMessage = ref('');
const API_URL = '/api/Vouchers';

// --- MODAL STATE ---
const showModal = ref(false);
const isEditing = ref(false); // true nếu là sửa, false nếu là tạo mới
const currentVoucher = ref({
    id: 0,
    code: '',
    discountValue: 0,
    isPercent: false, // true = %, false = tiền
    isActive: true,
    expiredAt: '' // Định dạng YYYY-MM-DDTHH:mm:ss
});

// --- HELPER FUNCTIONS ---
const getAuthHeaders = () => {
    const token = authGetters.token.value;
    return token ? { Authorization: `Bearer ${token}` } : {};
};

const formatValue = (voucher) => {
    if (voucher.isPercent) {
        return `${voucher.discountValue}%`;
    }
    return Number(voucher.discountValue).toLocaleString('vi-VN') + ' ₫';
};

const formatDate = (dateString) => {
    if (!dateString) return 'N/A';
    // Lấy ngày/tháng/năm
    return new Date(dateString).toLocaleDateString('vi-VN');
};

const getStatusText = (voucher) => {
    if (voucher.expiredAt && new Date(voucher.expiredAt) < new Date()) {
        return { text: 'Hết hạn', class: 'badge bg-secondary' };
    }
    return voucher.isActive
        ? { text: 'Hoạt động', class: 'badge bg-success' }
        : { text: 'Tạm ngưng', class: 'badge bg-warning text-dark' };
};

// --- API ACTIONS ---

// 1. Tải danh sách Voucher
const fetchVouchers = async () => {
    isLoading.value = true;
    errorMessage.value = '';
    try {
        const response = await axios.get(API_URL, {
            headers: getAuthHeaders()
        });
        vouchers.value = response.data;
    } catch (error) {
        console.error("Lỗi tải voucher:", error);
        errorMessage.value = 'Không thể tải danh sách Voucher.';
    } finally {
        isLoading.value = false;
    }
};

// 2. Mở Modal Tạo mới
const openCreateModal = () => {
    isEditing.value = false;
    currentVoucher.value = {
        id: 0,
        code: '',
        discountValue: 0,
        isPercent: false,
        isActive: true,
        expiredAt: new Date(Date.now() + 86400000).toISOString().substring(0, 16) // Mặc định 1 ngày sau
    };
    showModal.value = true;
};

// 3. Mở Modal Chỉnh sửa
const openEditModal = (voucher) => {
    isEditing.value = true;
    currentVoucher.value = { ...voucher };
    // Format Date cho input type="datetime-local" (YYYY-MM-DDTHH:mm)
    if (voucher.expiredAt) {
         currentVoucher.value.expiredAt = new Date(voucher.expiredAt).toISOString().substring(0, 16);
    }
    showModal.value = true;
};

// 4. Xử lý Tạo / Cập nhật Voucher
const handleSubmit = async () => {
    if (!currentVoucher.value.code || currentVoucher.value.discountValue <= 0 || !currentVoucher.value.expiredAt) {
        alert("Vui lòng điền đầy đủ Code, Giá trị giảm và Ngày hết hạn.");
        return;
    }

    try {
        if (isEditing.value) {
            // PUT (UPDATE)
            await axios.put(`${API_URL}/${currentVoucher.value.id}`, currentVoucher.value, {
                headers: getAuthHeaders()
            });
            alert('Cập nhật Voucher thành công!');
        } else {
            // POST (CREATE)
            await axios.post(API_URL, currentVoucher.value, {
                headers: getAuthHeaders()
            });
            alert('Tạo Voucher mới thành công!');
        }

        showModal.value = false;
        fetchVouchers(); // Tải lại danh sách
    } catch (error) {
        console.error("Lỗi:", error.response?.data || error);
        alert(`Thao tác thất bại: ${error.response?.data || 'Lỗi server.'}`);
    }
};

// 5. Xóa (Xóa cứng - dùng cho đơn giản, nếu backend hỗ trợ soft delete thì nên dùng soft delete)
const deleteVoucher = async (id, code) => {
    if (!confirm(`Bạn có chắc muốn XÓA VĨNH VIỄN Voucher ${code} không?`)) return;

    try {
        await axios.delete(`${API_URL}/${id}`, {
            headers: getAuthHeaders()
        });
        alert('Xóa Voucher thành công!');
        fetchVouchers();
    } catch (error) {
        console.error("Lỗi xóa:", error);
        alert(`Xóa thất bại: Vui lòng kiểm tra nếu Voucher này còn liên kết với đơn hàng.`);
    }
};

// 6. Kiểm tra hết hạn trên client (để hiển thị)
const isExpired = (expiredAt) => {
    return expiredAt && new Date(expiredAt) < new Date();
};

onMounted(fetchVouchers);
</script>

<template>
    <div class="card shadow-sm p-4 voucher-management">
        <h3 class="fw-bold text-success mb-3"><i class="bi bi-tag-fill me-2"></i> Quản lý Voucher</h3>
        
        <div class="d-flex justify-content-end mb-3">
            <button class="btn btn-success" @click="openCreateModal">
                <i class="bi bi-plus-lg me-1"></i> Thêm Voucher mới
            </button>
        </div>

        <div v-if="isLoading" class="text-center p-5">
            <div class="spinner-border text-success" role="status"></div>
            <p class="mt-2">Đang tải dữ liệu Voucher...</p>
        </div>
        
        <div v-else-if="errorMessage" class="alert alert-danger">{{ errorMessage }}</div>

        <div v-else class="table-responsive">
            <table class="table table-striped table-hover align-middle">
                <thead>
                    <tr>
                        <th>ID</th>
                        <th>Mã Voucher</th>
                        <th>Giá trị</th>
                        <th>Loại</th>
                        <th>Trạng thái</th>
                        <th>Ngày hết hạn</th>
                        <th>Hành động</th>
                    </tr>
                </thead>
                <tbody>
                    <tr v-for="voucher in vouchers" :key="voucher.id" :class="{'table-danger': isExpired(voucher.expiredAt)}">
                        <td>{{ voucher.id }}</td>
                        <td class="fw-bold">{{ voucher.code }}</td>
                        <td>{{ formatValue(voucher) }}</td>
                        <td>{{ voucher.isPercent ? 'Phần trăm (%)' : 'Số tiền cố định' }}</td>
                        <td>
                            <span :class="getStatusText(voucher).class">
                                {{ getStatusText(voucher).text }}
                            </span>
                        </td>
                        <td>{{ formatDate(voucher.expiredAt) }}</td>
                        <td>
                            <button class="btn btn-sm btn-info text-white me-2" @click="openEditModal(voucher)">
                                <i class="bi bi-pencil"></i> Sửa
                            </button>
                            <button class="btn btn-sm btn-danger" @click="deleteVoucher(voucher.id, voucher.code)">
                                <i class="bi bi-trash"></i> Xóa
                            </button>
                        </td>
                    </tr>
                </tbody>
            </table>
        </div>
    </div>

    <div v-if="showModal" class="modal-backdrop-custom">
        <div class="modal-custom modal-sm">
            <h4 class="fw-bold mb-4">{{ isEditing ? 'Chỉnh sửa Voucher' : 'Thêm Voucher mới' }}</h4>
            
            <form @submit.prevent="handleSubmit">
                <div class="mb-3">
                    <label class="form-label">Mã Voucher (*)</label>
                    <input type="text" class="form-control" v-model="currentVoucher.code" required>
                </div>

                <div class="mb-3">
                    <label class="form-label">Giá trị giảm (*)</label>
                    <input type="number" class="form-control" v-model.number="currentVoucher.discountValue" min="1" required>
                </div>

                <div class="mb-3 form-check form-switch">
                    <input class="form-check-input" type="checkbox" role="switch" id="isPercent" v-model="currentVoucher.isPercent">
                    <label class="form-check-label" for="isPercent">Là phần trăm (%)?</label>
                </div>

                <div class="mb-3 form-check form-switch">
                    <input class="form-check-input" type="checkbox" role="switch" id="isActive" v-model="currentVoucher.isActive">
                    <label class="form-check-label" for="isActive">Hoạt động?</label>
                </div>

                <div class="mb-3">
                    <label class="form-label">Ngày & Giờ hết hạn (*)</label>
                    <input type="datetime-local" class="form-control" v-model="currentVoucher.expiredAt" required>
                </div>

                <div class="d-flex justify-content-end mt-4">
                    <button type="button" class="btn btn-secondary me-2" @click="showModal = false">Hủy</button>
                    <button type="submit" class="btn btn-success">
                        {{ isEditing ? 'Lưu Thay đổi' : 'Thêm Voucher' }}
                    </button>
                </div>
            </form>
        </div>
    </div>
</template>

<style scoped>
.voucher-management {
    background-color: #fff;
    border-radius: 8px;
}
.table-danger {
    background-color: #f8d7da;
    opacity: 0.8;
}
.modal-backdrop-custom {
    position: fixed;
    inset: 0;
    background: rgba(0, 0, 0, 0.5);
    backdrop-filter: blur(2px);
    z-index: 1050; 
    display: flex;
    justify-content: center;
    align-items: center;
}
.modal-custom {
    background: white;
    padding: 30px;
    border-radius: 8px;
    max-width: 450px;
    width: 90%;
    box-shadow: 0 5px 15px rgba(0, 0, 0, 0.3);
}
</style>