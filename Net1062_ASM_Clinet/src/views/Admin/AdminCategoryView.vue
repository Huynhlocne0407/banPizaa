<script setup>
import { ref, onMounted } from 'vue';
import axios from 'axios';
import { useRouter } from 'vue-router';
// Import các đối tượng cần thiết từ store
import { authGetters, authActions } from '@/stores/auth'; 

const router = useRouter();
const categories = ref([]);
const isLoading = ref(true);
const errorMessage = ref('');

// State cho Modal
const showCreateModal = ref(false);
const showEditModal = ref(false);

// State cho Form Tạo/Sửa
const newCategoryName = ref('');
const newCategoryDescription = ref('');
const editingCategory = ref({
    id: null,
    name: '',
    description: ''
});

const API_CATEGORY_URL = '/api/Category';

// Lấy Token từ Getter 
const getAuthHeaders = () => {
    // FIX: Truy cập an toàn vào giá trị token
    const token = authGetters.token ? authGetters.token.value : null; 
    return token ? { Authorization: `Bearer ${token}` } : {};
};

// Hàm định dạng ngày
const formatDate = (dateString) => {
    if (!dateString) return '—';
    // Đảm bảo UTC nếu cần thiết, hoặc sử dụng cách bạn đã định nghĩa
    return new Date(dateString).toLocaleString('vi-VN');
};

// TẢI DỮ LIỆU
const loadCategories = async () => {
    isLoading.value = true;
    errorMessage.value = '';
    try {
        const response = await axios.get(API_CATEGORY_URL, {
            headers: getAuthHeaders()
        });
        categories.value = response.data;
    } catch (error) {
        console.error('Lỗi tải Category:', error);
        errorMessage.value = 'Không thể tải danh sách loại món. Vui lòng kiểm tra API và quyền.';
        // Xử lý lỗi 401/403
        if (error.response?.status === 401 || error.response?.status === 403) {
             alert('Phiên đăng nhập hết hạn hoặc không có quyền truy cập.');
             authActions.setLogout();
             router.push({ name: 'login' });
        }
    } finally {
        isLoading.value = false;
    }
};

// TẠO MỚI (POST)
const createCategory = async () => {
    if (!newCategoryName.value.trim()) {
        alert("Tên danh mục không được để trống!");
        return;
    }
    
    try {
        const dto = { 
            Name: newCategoryName.value,
            Description: newCategoryDescription.value 
        };

        await axios.post(API_CATEGORY_URL, dto, { headers: getAuthHeaders() });
        
        alert(`Tạo loại món "${newCategoryName.value}" thành công!`);
        
        // Reset Form
        newCategoryName.value = '';
        newCategoryDescription.value = '';
        showCreateModal.value = false;

        loadCategories();
    } catch (error) {
        console.error('Lỗi tạo Category:', error.response);
        alert(error.response?.data?.title || error.response?.data || 'Tạo loại món thất bại.');
    }
};

// CHỈNH SỬA (PUT)
const openEditModal = (category) => {
    editingCategory.value = {
        id: category.id,
        name: category.name,
        description: category.description || '' 
    };
    showEditModal.value = true;
};

const updateCategory = async () => {
    if (!editingCategory.value.name.trim()) {
        alert("Tên danh mục không được để trống!");
        return;
    }
    
    try {
        const id = editingCategory.value.id;
        const dto = { 
            Name: editingCategory.value.name,
            Description: editingCategory.value.description
        };
        
        await axios.put(`${API_CATEGORY_URL}/${id}`, dto, { headers: getAuthHeaders() });
        
        alert(`Cập nhật loại món "${editingCategory.value.name}" thành công!`);
        showEditModal.value = false;
        loadCategories();
        
    } catch (error) {
        console.error('Lỗi cập nhật Category:', error.response);
        alert(error.response?.data?.title || error.response?.data || 'Cập nhật loại món thất bại.');
    }
};

// XÓA MỀM (DELETE)
const deleteCategory = async (id, name) => {
    if (!confirm(`Bạn có chắc chắn muốn XÓA loại món "${name}" không?`)) return;

    try {
        await axios.delete(`${API_CATEGORY_URL}/${id}`, { headers: getAuthHeaders() });
        
        alert(`Xóa mềm loại món "${name}" thành công!`);
        loadCategories();
        
    } catch (error) {
        console.error('Lỗi xóa Category:', error.response);
        alert(error.response?.data || 'Xóa loại món thất bại. Đảm bảo không có món ăn nào đang sử dụng danh mục này.');
    }
};


onMounted(loadCategories);
</script>

<template>
    <div class="card p-4 category-management-fancy">
        
        <div class="d-flex justify-content-between align-items-center mb-4 border-bottom pb-3">
            <h3 class="fw-bold text-primary m-0"><i class="bi bi-tags-fill me-2"></i> Quản lý Loại Món Ăn</h3>
            <button class="btn btn-primary btn-create-custom" @click="showCreateModal = true">
                <i class="bi bi-plus-lg me-1"></i> Thêm danh mục mới
            </button>
        </div>
        
        <p v-if="errorMessage" class="alert alert-danger">{{ errorMessage }}</p>

        <div v-if="isLoading && !errorMessage" class="text-center p-5">
            <div class="spinner-border text-primary" role="status"></div>
            <p class="mt-2">Đang tải danh sách loại món...</p>
        </div>
        
        <div v-else-if="categories.length === 0" class="alert alert-info text-center">
            <i class="bi bi-info-circle me-2"></i> Chưa có loại món nào đang hoạt động.
        </div>
        
        <div v-else class="table-responsive">
            <table class="table table-bordered table-striped table-hover align-middle category-table-custom">
                <thead class="table-header-custom">
                    <tr>
                        <th style="width: 10%;">ID</th>
                        <th style="width: 25%;">Tên danh mục</th>
                        <th style="width: 35%;">Mô tả</th>
                        <th style="width: 15%;">Ngày tạo</th>
                        <th style="width: 15%;">Thao tác</th>
                    </tr>
                </thead>
                <tbody>
                    <tr v-for="category in categories" :key="category.id">
                        <td class="text-center fw-bold text-muted">{{ category.id }}</td>
                        <td class="fw-bold">{{ category.name }}</td> 
                        <td>{{ category.description || "—" }}</td>
                        <td>{{ formatDate(category.createdAt) }}</td>
                        
                        <td class="text-nowrap">
                            <button class="btn btn-warning btn-sm me-2 btn-action-custom"
                                @click="openEditModal(category)">
                                <i class="bi bi-pencil"></i> Sửa
                            </button>
                            
                            <button class="btn btn-danger btn-sm btn-action-custom"
                                @click="deleteCategory(category.id, category.name)">
                                <i class="bi bi-trash"></i> Xóa
                            </button>
                        </td>
                    </tr>
                </tbody>
            </table>
        </div>
        
        <div v-if="showCreateModal" class="modal-backdrop-custom">
            <div class="modal-custom modal-sm">
                <h4 class="fw-bold mb-4 text-primary border-bottom pb-2">Thêm danh mục mới</h4>
                
                <input class="form-control mb-3" placeholder="Tên danh mục (*)"
                        v-model="newCategoryName">
                
                <textarea class="form-control mb-4" placeholder="Mô tả (Tùy chọn)"
                              v-model="newCategoryDescription" rows="3"></textarea>
                
                <div class="d-flex justify-content-end gap-2">
                    <button class="btn btn-secondary" @click="showCreateModal = false">
                        Hủy
                    </button>
                    <button class="btn btn-success" @click="createCategory">
                        <i class="bi bi-check-lg me-1"></i> Tạo
                    </button>
                </div>
            </div>
        </div>
        
        <div v-if="showEditModal" class="modal-backdrop-custom">
            <div class="modal-custom modal-sm">
                <h4 class="fw-bold mb-4 text-warning border-bottom pb-2">Chỉnh sửa danh mục #{{ editingCategory.id }}</h4>
                
                <input class="form-control mb-3"
                    v-model="editingCategory.name"
                    placeholder="Tên danh mục (*)">
                
                <textarea class="form-control mb-4"
                    v-model="editingCategory.description"
                    placeholder="Mô tả (Tùy chọn)" rows="3"></textarea>
                
                <div class="d-flex justify-content-end gap-2">
                    <button class="btn btn-secondary" @click="showEditModal = false">
                        Hủy
                    </button>
                    <button class="btn btn-primary" @click="updateCategory">
                        <i class="bi bi-save me-1"></i> Lưu Cập nhật
                    </button>
                </div>
            </div>
        </div>
        
    </div>
</template>
    
<style scoped>
/* Container Chính */
.category-management-fancy {
    background-color: #fff;
    border-radius: 12px;
    box-shadow: 0 4px 12px rgba(0, 0, 0, 0.08); 
}

/* Nút Tạo mới */
.btn-create-custom {
    font-weight: bold;
    background-color: #1a73e8; 
    border-color: #1a73e8;
    transition: all 0.2s;
}

.btn-create-custom:hover {
    transform: translateY(-1px);
    box-shadow: 0 2px 4px rgba(0, 0, 0, 0.1);
}

/* Bảng Dữ liệu */
.category-table-custom {
    border-color: #e9ecef;
}

.table-header-custom {
    background-color: #f1f1f1; 
    color: #343a40;
    border-bottom: 2px solid #dee2e6;
}

.category-table-custom tbody tr:hover {
    background-color: #f5f5f5; 
}

/* Nút hành động trong bảng */
.btn-action-custom {
    font-size: 0.8rem;
    padding: 5px 10px;
}

/* Modal Styling */
.modal-backdrop-custom {
    position: fixed;
    inset: 0;
    background: rgba(0, 0, 0, 0.55); 
    backdrop-filter: blur(3px); 
    z-index: 1050; 
    display: flex;
    justify-content: center;
    align-items: center;
}

.modal-custom {
    background: white;
    padding: 30px;
    border-radius: 12px;
    width: 450px;
    max-width: 90%;
    box-shadow: 0 10px 30px rgba(0, 0, 0, 0.4); 
    animation: fadeIn 0.3s ease-out;
}

/* Animation cho Modal */
@keyframes fadeIn {
    from {
        opacity: 0;
        transform: translateY(-20px);
    }
    to {
        opacity: 1;
        transform: translateY(0);
    }
}
</style>