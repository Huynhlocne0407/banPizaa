<script setup>
import { ref, onMounted, computed } from 'vue';
import axios from 'axios';
import { useRoute, useRouter } from 'vue-router';
import { authGetters, authState } from '@/stores/auth'; 
    
const route = useRoute();
const router = useRouter();

const comboId = ref(parseInt(route.params.id));

const comboData = ref({
    Name: '',
    Description: '',
    ImageUrl: null,
    ImageFile: null,
    SelectedFoods: [],
    DeletedAt: null, 
    Price: 0, 
});

const availableFoods = ref([]);
const categories = ref([]); 
const selectedCategoryId = ref('all'); 
    
const isLoading = ref(true);
const isSaving = ref(false);
const errorMessage = ref('');
    
// --- State cho Modal Chi tiết Món ăn ---
const showFoodDetailModal = ref(false);
const selectedFoodDetail = ref(null);

const API_COMBOS_URL = '/api/Comboes';
const API_FOODS_URL = '/api/Foods';
const API_CATEGORY_URL = '/api/Category';
const API_BASE_URL = 'https://localhost:7119';
    
const getAuthHeaders = () => {
    const token = authState.token; 
    if (token) {
        return { Authorization: `Bearer ${token}` };
    }
    return {};
};
  
const newFilePreview = computed(() => {
    if (comboData.value.ImageFile) {
        return URL.createObjectURL(comboData.value.ImageFile);
    }
    return null;
});

const formatImage = (imgPath) => {
    if (!imgPath) return null;
    return imgPath.startsWith('/') ? `${API_BASE_URL}${imgPath}` : `${API_BASE_URL}/${imgPath}`;
};

const formatFoodImage = (imgPath) => {
    if (!imgPath) return "/Img/default.png";
    return imgPath.startsWith('/') ? `${API_BASE_URL}${imgPath}` : `${API_BASE_URL}/${imgPath}`;
};

const formatPrice = (price) => {
    if (price === undefined || price === null) return 'N/A';
    return Number(price).toLocaleString('vi-VN') + ' ₫';
};

const filteredFoods = computed(() => {
    if (!selectedCategoryId.value || selectedCategoryId.value === 'all') {
        return availableFoods.value;
    }
    const id = parseInt(selectedCategoryId.value);
    return availableFoods.value.filter(food => food.categoryId === id); 
});

const calculatedRetailValue = computed(() => {
    if (comboData.value.SelectedFoods.length === 0) return 0;

    return comboData.value.SelectedFoods.reduce((sum, foodId) => {
        const food = availableFoods.value.find(f => f.id === foodId);
        return sum + (food?.price || 0); 
    }, 0);
});

const calculatedComboPrice = computed(() => {
    const retailValue = calculatedRetailValue.value;
    const discountedPrice = retailValue * 0.89;
    return Math.round(discountedPrice); 
});

const isFoodSelected = (foodId) => {
    return comboData.value.SelectedFoods.includes(foodId);
};

const toggleFoodSelection = (foodId) => {
    const index = comboData.value.SelectedFoods.indexOf(foodId);
    if (index > -1) {
        comboData.value.SelectedFoods.splice(index, 1);
    } else {
        comboData.value.SelectedFoods.push(foodId);
    }
};

const openFoodDetail = (food) => {
    selectedFoodDetail.value = food;
    showFoodDetailModal.value = true;
};

const fetchInitialData = async () => {
    try {
        const headers = getAuthHeaders();
        
        const [foodsRes, categoryRes] = await Promise.all([
            axios.get(`${API_FOODS_URL}/active`, { headers }), 
            axios.get(API_CATEGORY_URL, { headers: getAuthHeaders() }) 
        ]);
    
        availableFoods.value = foodsRes.data.map(food => ({
            ...food,
            imageUrl: formatFoodImage(food.imageUrl)
        }));
        categories.value = categoryRes.data;
    
    } catch (err) {
        console.error('Lỗi tải dữ liệu ban đầu:', err.response || err);
        errorMessage.value = 'Không thể tải danh sách món ăn hoặc Category.';
        return;
    }
    
    await fetchComboDetails();
    isLoading.value = false;
};
  
const fetchComboDetails = async () => {
    try {
        const res = await axios.get(`${API_COMBOS_URL}/${comboId.value}`, {
            headers: getAuthHeaders()
        });
        const data = res.data;
        
        comboData.value.Name = data.name;
        comboData.value.Description = data.description;
        comboData.value.ImageUrl = data.imageUrl;
        comboData.value.DeletedAt = data.deletedAt; 
        comboData.value.Price = data.price;
        
        comboData.value.SelectedFoods =
            data.comboFoods?.map((cf) => cf.foodId) ?? [];
        
    } catch (error) {
        console.error('Lỗi tải combo:', error.response || error);
        alert('Không tìm thấy Combo hoặc không có quyền truy cập.');
        router.push({ name: 'admin-combos' });
    }
};
  
const handleFileChange = (e) => {
    const file = e.target.files?.[0] || null;
    comboData.value.ImageFile = file;
};
  
const handleUpdateCombo = async () => { 
    if (!comboData.value.Name || calculatedComboPrice.value <= 0 || comboData.value.SelectedFoods.length === 0) {
        alert('Vui lòng nhập Tên, chọn ít nhất một món ăn và đảm bảo giá Combo lớn hơn 0.');
        return;
    }
    
    if (!comboData.value.ImageUrl && !comboData.value.ImageFile) {
        alert('Vui lòng chọn ảnh cho Combo.');
        return;
    }
    
    isSaving.value = true;
    errorMessage.value = '';
    
    const formData = new FormData();
    
    formData.append('Name', comboData.value.Name);
    formData.append('Price', calculatedComboPrice.value); 
    formData.append('Description', comboData.value.Description || '');
    
    if (comboData.value.ImageFile) {
        formData.append('ImageFile', comboData.value.ImageFile);
    } 
    
    comboData.value.SelectedFoods.forEach(foodId => {
        formData.append('SelectedFoods', foodId.toString());
    });
    
    try {
        await axios.put(`${API_COMBOS_URL}/${comboId.value}`, formData, {
            headers: getAuthHeaders(),
        });
        
        alert('Cập nhật Combo thành công!');
        router.push({ name: 'admin-combos' });
        
    } catch (error) {
        console.error('LỖI CẬP NHẬT COMBO:', error.response); 
        let msg = error.response?.data?.message || 'Cập nhật Combo thất bại.';
        if (error.response?.status === 400 && error.response.data?.errors) {
            const errors = Object.values(error.response.data.errors).flat().join('; ');
            msg = `Lỗi dữ liệu: ${errors}`;
        }
        
        errorMessage.value = msg;
    } finally {
        isSaving.value = false;
    }
};

const handleRestore = async () => { 
    if (!confirm('Bạn có muốn KHÔI PHỤC (Restore) Combo này không?')) return;
    
    isSaving.value = true;
    try {
        await axios.post(`${API_COMBOS_URL}/restore/${comboId.value}`, {}, {
            headers: getAuthHeaders()
        });
        alert('Combo đã được khôi phục thành công.');
        await fetchComboDetails(); 
    } catch (error) {
        alert('Khôi phục thất bại.');
    } finally {
        isSaving.value = false;
    }
};

const handleDelete = async () => { 
    if (!confirm('Bạn có muốn TẠM DỪNG (Delete/Soft Delete) Combo này không?')) return;

    isSaving.value = true;
    try {
        await axios.delete(`${API_COMBOS_URL}/${comboId.value}`, {
            headers: getAuthHeaders()
        });
        alert('Combo đã được tạm dừng/xóa mềm thành công.');
        await fetchComboDetails(); 
    } catch (error) {
        alert('Tạm dừng Combo thất bại.');
    } finally {
        isSaving.value = false;
    }
};
  
onMounted(fetchInitialData);
</script>
  
<template>
    <div class="card shadow-lg p-5 combo-create-form">
        
        <h3 class="fw-bold text-info mb-4">
            <i class="bi bi-pencil-square me-2"></i> Chỉnh sửa Combo: {{ comboData.Name || '#' + comboId }}
        </h3>
    
        <div v-if="isLoading" class="text-center p-5">
            <div class="spinner-border text-info" role="status"></div>
            <p class="mt-2">Đang tải chi tiết Combo...</p>
        </div>
        
        <p v-else-if="errorMessage" class="alert alert-danger mt-2">{{ errorMessage }}</p>

        <form v-else @submit.prevent="handleUpdateCombo">

            <div class="row">
                <div class="col-md-6">
                    
                    <div class="mb-3">
                        <label for="name" class="form-label">Tên Combo (*)</label>
                        <input type="text" id="name" class="form-control" v-model="comboData.Name" required>
                    </div>

                    <div class="row">
                        <div class="col-md-6 mb-3">
                            <div class="mb-3 border rounded p-3 bg-light">
                                <label class="form-label d-block mb-1">Giá Combo Dự kiến</label>
                                <p class="fs-4 fw-bold text-danger m-0">
                                    {{ formatPrice(calculatedComboPrice) }}
                                </p>
                                <small class="text-muted">Tổng bán lẻ: {{ formatPrice(calculatedRetailValue) }}</small>
                            </div>
                        </div>
                        
                        <div class="col-md-6 mb-3">
                            <label class="form-label">Trạng thái Combo</label>
                            <div class="mt-2">
                                <span v-if="comboData.DeletedAt" class="badge bg-danger fs-6 me-3">Đã Tạm dừng (Xóa mềm)</span>
                                <span v-else class="badge bg-success fs-6 me-3">Đang hoạt động</span>
                            </div>
                        </div>
                    </div>
        
                    <div class="mb-3">
                        <label for="description" class="form-label">Mô tả</label>
                        <textarea id="description" class="form-control" v-model="comboData.Description" rows="3"></textarea>
                    </div>
                    
                    <div v-if="comboData.ImageUrl && !newFilePreview" class="mb-3">
                        <label class="form-label">Ảnh hiện tại:</label>
                        <img :src="formatImage(comboData.ImageUrl)" alt="Current Combo Image" class="img-preview">
                    </div>
                    
                    <div v-else-if="newFilePreview" class="mb-3">
                        <label class="form-label">Xem trước ảnh mới:</label>
                        <img :src="newFilePreview" alt="New Combo Image Preview" class="img-preview">
                    </div>
        
                    <div class="mb-4">
                        <label for="newImage" class="form-label">Thay đổi Ảnh</label>
                        <input 
                            type="file" 
                            id="newImage" 
                            class="form-control" 
                            @change="handleFileChange" 
                            accept="image/*"
                        >
                        <small class="text-muted">Chọn file mới sẽ thay thế ảnh hiện tại.</small>
                    </div>
                </div>

                <div class="col-md-6">
                    <h5 class="mb-3 fw-bold">Chọn các món ăn trong Combo (*)</h5>

                    <div class="mb-3">
                        <label for="filterCategory" class="form-label mb-2 d-block">Lọc theo Danh mục:</label>
                        <select id="filterCategory" class="form-select w-auto form-select-sm" v-model="selectedCategoryId">
                            <option value="all">-- Tất cả món ăn --</option>
                            <option v-for="cat in categories" :key="cat.id" :value="cat.id">
                                {{ cat.name }}
                            </option>
                        </select>
                    </div>

                    <div class="food-selection-list border rounded">
                        <p v-if="filteredFoods.length === 0" class="text-muted small m-0 p-3 text-center">Không có món ăn nào trong danh mục này.</p>
                        
                        <div v-for="food in filteredFoods" :key="food.id" class="food-item-row" :class="{'selected-food': isFoodSelected(food.id)}" @click.stop="toggleFoodSelection(food.id)">
                            
                            <input class="form-check-input flex-shrink-0 me-3" type="checkbox" 
                                :id="'food-' + food.id"
                                :value="food.id"
                                :checked="isFoodSelected(food.id)"
                                @change.stop="toggleFoodSelection(food.id)"
                            >
                            
                            <div class="food-info flex-grow-1">
                                <img :src="food.imageUrl" alt="Food Image" class="food-thumb me-2">
                                <label class="form-check-label flex-grow-1" :for="'food-' + food.id">
                                    <span class="fw-bold text-dark">{{ food.name }}</span> 
                                    <span class="text-danger small ms-2">({{ formatPrice(food.price) }})</span>
                                </label>
                            </div>
                            <i class="bi bi-eye text-info view-detail-icon flex-shrink-0" @click.stop="openFoodDetail(food)"></i>
                        </div>
                    </div>
                    <small class="text-danger mt-2 d-block" v-if="comboData.SelectedFoods.length === 0">
                        Vui lòng chọn ít nhất một món ăn cho Combo.
                    </small>
                </div>
            </div>

            <div class="d-flex justify-content-between border-top pt-4 mt-4">
                <div class="d-flex gap-2">
                    <button type="button" class="btn btn-outline-secondary" @click="router.push({ name: 'admin-combos' })">
                        <i class="bi bi-arrow-left me-1"></i> Quay lại
                    </button>
                    
                    <button v-if="!comboData.DeletedAt" type="button" class="btn btn-danger" @click="handleDelete" :disabled="isSaving">
                        <i class="bi bi-pause-circle me-1"></i> Tạm dừng
                    </button>
                    <button v-else type="button" class="btn btn-success" @click="handleRestore" :disabled="isSaving">
                        <i class="bi bi-arrow-counterclockwise me-1"></i> Khôi phục
                    </button>
                </div>
                
                <button type="submit" class="btn btn-info text-white" :disabled="isSaving || comboData.SelectedFoods.length === 0">
                    <span v-if="isSaving" class="spinner-border spinner-border-sm me-2"></span>
                    <i v-else class="bi bi-save me-1"></i> Lưu Thay đổi (Thông tin chính)
                </button>
            </div>
        </form>

        <div v-if="showFoodDetailModal && selectedFoodDetail" class="modal-backdrop-custom">
            <div class="modal-custom modal-lg">
                <div class="d-flex justify-content-between align-items-center border-bottom mb-3 pb-2">
                    <h4 class="fw-bold text-info m-0">Chi tiết Món ăn: {{ selectedFoodDetail.name }}</h4>
                    <button type="button" class="btn-close" @click="showFoodDetailModal = false"></button>
                </div>

                <div class="row">
                    <div class="col-md-4 text-center">
                        <img :src="selectedFoodDetail.imageUrl" alt="Food Image" class="img-fluid rounded shadow-sm mb-3 modal-food-img">
                    </div>
                    <div class="col-md-8">
                        <p><strong>ID:</strong> {{ selectedFoodDetail.id }}</p>
                        <p><strong>Giá:</strong> <span class="fw-bold text-danger">{{ formatPrice(selectedFoodDetail.price) }}</span></p>
                        <p><strong>Danh mục:</strong> {{ categories.find(c => c.id === selectedFoodDetail.categoryId)?.name || 'N/A' }}</p>
                        <p><strong>Mô tả:</strong> {{ selectedFoodDetail.description || 'Không có mô tả chi tiết.' }}</p>
                    </div>
                </div>

                <div class="d-flex justify-content-end mt-4">
                    <button class="btn btn-primary" 
                        @click="toggleFoodSelection(selectedFoodDetail.id); showFoodDetailModal = false;">
                        <i class="bi" :class="isFoodSelected(selectedFoodDetail.id) ? 'bi-dash-circle' : 'bi-plus-circle'"></i>
                        {{ isFoodSelected(selectedFoodDetail.id) ? 'Bỏ chọn' : 'Thêm vào Combo' }}
                    </button>
                    <button class="btn btn-secondary ms-2" @click="showFoodDetailModal = false">
                        Đóng
                    </button>
                </div>
            </div>
        </div>
    </div>
</template>
  
<style scoped>
/* ---------------------------------------------------- */
/* CSS KẾ THỪA TỪ ADMINCOMBO CREATE VIEW */
/* ---------------------------------------------------- */

/* Đảm bảo tên class chính khớp để kích hoạt CSS */
.combo-create-form {
    background-color: #fff;
    border-radius: 12px;
    box-shadow: 0 4px 12px rgba(0, 0, 0, 0.08);
}
.img-preview {
    max-height: 120px; 
    display: block; 
    border: 1px solid #ccc;
    border-radius: 6px;
}

/* Danh sách chọn món ăn - Đồng bộ với Create */
.food-selection-list {
    /* Tối ưu hóa padding/margin */
    max-height: 350px;
    overflow-y: auto;
    border-color: #ddd !important;
    border-radius: 8px;
    padding: 0 !important;
}

.food-item-row {
    display: flex;
    align-items: center;
    padding: 10px 15px;
    border-bottom: 1px solid #f0f0f0;
    cursor: pointer;
    transition: background-color 0.1s;
}

.food-item-row:last-child {
    border-bottom: none;
}

.food-item-row:hover {
    background-color: #f8f9fa;
}

.selected-food {
    background-color: #e6f7ff;
}

.food-thumb {
    width: 48px;
    height: 48px;
    object-fit: cover;
    border-radius: 6px;
    border: 1px solid #ddd;
}

.food-info {
    display: flex;
    align-items: center;
    padding-left: 12px;
}

.food-info .fw-bold {
    font-size: 0.95rem;
    color: #212529;
}
.food-info .small {
    font-size: 0.85rem;
    font-weight: 500;
}

.view-detail-icon {
    font-size: 1.1rem;
    opacity: 0.4;
    transition: opacity 0.2s;
}

.food-item-row:hover .view-detail-icon {
    opacity: 0.8;
}

/* Modal Styles */
.modal-backdrop-custom {
    position: fixed;
    inset: 0;
    background: rgba(0, 0, 0, 0.65);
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
    box-shadow: 0 10px 30px rgba(0, 0, 0, 0.5);
    max-width: 700px;
    width: 90%;
}

.modal-food-img {
    height: 200px; 
    width: 100%;
    object-fit: cover;
    border-radius: 8px;
}
</style>