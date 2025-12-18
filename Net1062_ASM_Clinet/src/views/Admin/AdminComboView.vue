<script setup>
import { ref, onMounted } from 'vue';
import axios from 'axios';
import { useRouter } from 'vue-router';
import { authGetters } from '@/stores/auth';
   
const router = useRouter();
const combos = ref([]);
const isLoading = ref(true);
const errorMessage = ref('');
const API_COMBOS_URL = '/api/Comboes';
// 🔑 FIX: Định nghĩa Base URL của Backend (Đảm bảo đúng với cấu hình Proxy/Server)
const API_BASE_URL = 'https://localhost:7119'; 
   
const getAuthHeaders = () => 
{
    const token = authGetters.token.value; // Dùng authGetters để lấy Token an toàn
    return { Authorization: `Bearer ${token}` };
};

// 🔑 Thêm lại các hàm tiện ích bị thiếu
const formatPrice = (price) => {
    if (price === undefined || price === null) return 'N/A';
    return Number(price).toLocaleString('vi-VN') + ' ₫';
};
   
const formatDate = (dateString) => {
    if (!dateString) return 'N/A';
    return new Date(dateString).toLocaleDateString('vi-VN');
};
   
// 🔑 HÀM: Định dạng đường dẫn ảnh
const formatImage = (imgPath) => 
{
    if (!imgPath) return "/Img/default.png"; // Fallback ảnh
    
    // Ghép với Base URL nếu đó là đường dẫn tương đối
    if (imgPath.startsWith('/')) {
        return `${API_BASE_URL}${imgPath}`; 
    }
    return `${API_BASE_URL}/${imgPath}`;
};
   
// 1. Tải tất cả Combo (Admin endpoint)
const fetchAllCombos = async () => {
    isLoading.value = true;
    errorMessage.value = '';
    try {
        const response = await axios.get(API_COMBOS_URL, {
            headers: getAuthHeaders()
        });
        // 🔑 FIX: Ánh xạ ảnh sau khi tải thành công
        combos.value = response.data.map(combo => ({
            ...combo,
            // Sử dụng formatImage để tạo URL đầy đủ trước khi gán
            imageUrl: formatImage(combo.imageUrl) 
        }));

    } catch (error) {
        console.error('Lỗi tải Combos:', error);
        errorMessage.value = 'Không thể tải danh sách Combo. Vui lòng kiểm tra quyền Admin.';
    } finally {
        isLoading.value = false;
    }
};

// 2. Xóa mềm Combo (Soft Delete)
const softDeleteCombo = async (id) => {
    if (!confirm('Bạn có chắc chắn muốn XÓA TẠM THỜI Combo này không?')) return;
    
    try {
        await axios.delete(`${API_COMBOS_URL}/${id}`, {
            headers: getAuthHeaders()
        });
        alert('Xóa mềm Combo thành công!');
        fetchAllCombos(); // Tải lại danh sách
    } catch (error) {
        console.error('Lỗi xóa Combo:', error);
        alert('Xóa Combo thất bại.');
    }
};
   
// 3. Khôi phục Combo
const restoreCombo = async (id) => {
    if (!confirm('Bạn có chắc chắn muốn KHÔI PHỤC Combo này không?')) return;
    
    const API_RESTORE_URL = `/api/Comboes/restore/${id}`; 
    
    try {
        await axios.post(API_RESTORE_URL, {}, {
            headers: getAuthHeaders()
        });
        alert('Khôi phục Combo thành công!');
        fetchAllCombos(); 
    } catch (error) {
        console.error('Lỗi khôi phục Combo:', error);
        alert('Khôi phục Combo thất bại.');
    }
};
   
onMounted(() => {
    fetchAllCombos();
});
</script>

<template>
    <div class="card shadow-sm p-4 combo-management">
        <h3 class="fw-bold text-info mb-3">
            <i class="bi bi-gift-fill me-2"></i> Quản lý Combo Sản phẩm
        </h3>

        <div class="d-flex justify-content-end mb-3">
            <button class="btn btn-success" @click="router.push({ name: 'admin-combos-create' })">
                <i class="bi bi-plus-lg me-1"></i> Thêm Combo mới
            </button>
        </div>

        <!-- Loading -->
        <div v-if="isLoading" class="text-center p-5">
            <div class="spinner-border text-info" role="status"></div>
            <p class="mt-2">Đang tải dữ liệu Combo...</p>
        </div>

        <!-- Error -->
        <div v-else-if="errorMessage" class="alert alert-danger">
            {{ errorMessage }}
        </div>

        <!-- Empty -->
        <div v-else-if="combos.length === 0" class="text-center p-5 text-muted">
            Chưa có Combo nào được tạo.
        </div>

        <!-- Table -->
        <div v-else class="table-responsive">
            <table class="table table-striped table-hover align-middle">
                <thead>
                    <tr>
                        <th>ID</th>
                        <th>Ảnh</th>
                        <th>Tên Combo</th>
                        <th>Giá</th>
                        <th>Mô tả</th>
                        <th>Trạng thái</th>
                        <th>Hành động</th>
                    </tr>
                </thead>
                <tbody>
                    <tr 
                        v-for="combo in combos" 
                        :key="combo.id" 
                        :class="{ 'table-warning': combo.deletedAt }"
                    >
                        <td>{{ combo.id }}</td>

                        <td>
                            <img :src="combo.imageUrl" alt="Combo Image"
                                 style="width: 50px; height: 50px; object-fit: cover;">
                        </td>

                        <td>
                            {{ combo.name }}
                            <span v-if="combo.deletedAt" class="badge bg-danger ms-2">Đã Xóa</span>
                        </td>

                        <td>{{ formatPrice(combo.price) }}</td>

                        <td>{{ combo.description.substring(0, 50) }}...</td>

                        <td>
                            <span :class="{ 'text-success': !combo.deletedAt, 'text-danger': combo.deletedAt }">
                                {{ combo.deletedAt ? 'Đã xóa' : 'Hoạt động' }}
                            </span>
                        </td>

                        <td class="d-flex align-items-center">

                            <!-- Nút Sửa (ACTIVE) -->
                            <router-link
                                v-if="!combo.deletedAt"
                                :to="{ name: 'admin-combos-edit', params: { id: combo.id } }"
                                class="btn btn-sm btn-info text-white me-2"
                            >
                                Sửa
                            </router-link>

                            <!-- Nút Sửa bị disabled nếu combo đã xóa -->
                            <button 
                                v-else 
                                class="btn btn-sm btn-secondary text-white me-2" 
                                disabled
                            >
                                Sửa
                            </button>

                            <!-- Xóa mềm -->
                            <button 
                                v-if="!combo.deletedAt" 
                                class="btn btn-sm btn-danger me-2"
                                @click="softDeleteCombo(combo.id)"
                            >
                                Xóa
                            </button>

                            <!-- Khôi phục -->
                            <button 
                                v-else 
                                class="btn btn-sm btn-success me-2"
                                @click="restoreCombo(combo.id)"
                            >
                                Khôi phục
                            </button>

                        </td>
                    </tr>
                </tbody>
            </table>
        </div>
    </div>
</template>


<style scoped>
.combo-management {
    background-color: #fff;
    border-radius: 8px;
}

.table-warning {
    opacity: 0.7;
}
</style>
