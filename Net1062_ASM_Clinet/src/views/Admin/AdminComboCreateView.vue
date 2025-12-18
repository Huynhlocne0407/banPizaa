<script setup>
import { ref, onMounted, computed } from 'vue';
import axios from 'axios';
import { useRouter } from 'vue-router';
// FIX IMPORT: Import authState để lấy token trực tiếp
import { authGetters, authState } from '@/stores/auth'; 
    
const router = useRouter();

// --- State ---
const comboData = ref({
    Name: '',
    // KHÔNG cần Price vì giá được tính tự động
    Description: '',
    ImageFile: null,
    SelectedFoods: [], // Chứa Food ID
});
    
const availableFoods = ref([]);
const categories = ref([]); 
const selectedCategoryId = ref('all'); 
    
const isLoading = ref(true);
const isSaving = ref(false);
const errorMessage = ref('');

// --- Modal Chi tiết Món ăn ---
const showFoodDetailModal = ref(false);
const selectedFoodDetail = ref(null);

// --- API & Auth ---
const API_COMBOS_URL = '/api/Comboes';
const API_FOODS_URL = '/api/Foods';
const API_CATEGORY_URL = '/api/Category';
const API_BASE_URL = 'https://localhost:7119';

// FIX TOKEN GETTER AN TOÀN: Lấy Token từ authState
const getAuthHeaders = () => {
    // Truy cập giá trị token (string) từ authState
    const token = authState.token; 
    
    if (token) {
        return { Authorization: `Bearer ${token}` };
    }
    return {};
};

// --- Computed ---
const filePreview = computed(() => {
    if (comboData.value.ImageFile) {
        return URL.createObjectURL(comboData.value.ImageFile);
    }
    return null;
});
    
const filteredFoods = computed(() => {
    if (!selectedCategoryId.value || selectedCategoryId.value === 'all') {
        return availableFoods.value;
    }
    const id = parseInt(selectedCategoryId.value);
    return availableFoods.value.filter(food => food.categoryId === id); 
});

// LOGIC TÍNH GIÁ COMBO TỰ ĐỘNG
const calculatedRetailValue = computed(() => {
    if (comboData.value.SelectedFoods.length === 0) return 0;

    return comboData.value.SelectedFoods.reduce((sum, foodId) => {
        const food = availableFoods.value.find(f => f.id === foodId);
        // Giả định Quantity = 1 cho mỗi món ăn
        return sum + (food?.price || 0); 
    }, 0);
});

const calculatedComboPrice = computed(() => {
    const retailValue = calculatedRetailValue.value;
    // Áp dụng giảm giá 11% (x 0.89)
    const discountedPrice = retailValue * 0.89;
    // Làm tròn
    return Math.round(discountedPrice); 
});

// --- Helper Functions ---
const formatPrice = (price) => {
    if (price === undefined || price === null) return 'N/A';
    return Number(price).toLocaleString('vi-VN') + ' ₫';
};

const formatFoodImage = (imgPath) => {
    if (!imgPath) return "/Img/default.png";
    return imgPath.startsWith('/') ? `${API_BASE_URL}${imgPath}` : `${API_BASE_URL}/${imgPath}`;
};

// --- Logic Modal ---
const openFoodDetail = (food) => {
    selectedFoodDetail.value = food;
    showFoodDetailModal.value = true;
};

const toggleFoodSelection = (foodId) => {
    const index = comboData.value.SelectedFoods.indexOf(foodId);
    if (index > -1) {
        comboData.value.SelectedFoods.splice(index, 1);
    } else {
        comboData.value.SelectedFoods.push(foodId);
    }
};

// --- Fetch Data ---
const fetchInitialData = async () => {
    try {
        const headers = getAuthHeaders();
        const [foodsRes, categoryRes] = await Promise.all([
            // Thêm headers xác thực vào GET foods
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
        if (err.response?.status === 401 || err.response?.status === 403) {
             router.push({ name: 'login' });
        }
    } finally {
        isLoading.value = false;
    }
};
    
// --- Handle File ---
const handleFileChange = (event) => {
    const file = event.target.files ? event.target.files[0] : null;
    comboData.value.ImageFile = file;
};
    
// --- Create Combo ---
const handleCreateCombo = async () => {
    // FIX CHECK: Kiểm tra giá tự tính và ảnh
    if (!comboData.value.Name || calculatedComboPrice.value <= 0 || comboData.value.SelectedFoods.length === 0) {
        alert('Vui lòng nhập Tên, chọn ít nhất một món ăn và đảm bảo giá Combo lớn hơn 0.');
        return;
    }
    if (!comboData.value.ImageFile) {
        alert('Vui lòng chọn ảnh cho Combo.');
        return;
    }
    
    isSaving.value = true;
    errorMessage.value = '';
    
    const formData = new FormData();
    
    formData.append('Name', comboData.value.Name);
    // Gửi giá TÍNH TOÁN tự động
    formData.append('Price', calculatedComboPrice.value); 
    formData.append('Description', comboData.value.Description || '');
    
    if (comboData.value.ImageFile) {
        formData.append('ImageFile', comboData.value.ImageFile);
    }
    
    // Gửi List<int> SelectedFoods
    comboData.value.SelectedFoods.forEach(foodId => {
        formData.append('SelectedFoods', foodId.toString());
    });
    
    try {
        await axios.post(API_COMBOS_URL, formData, {
            headers: getAuthHeaders(),
        });
        
        alert('Tạo Combo mới thành công!');
        router.push({ name: 'admin-combos' });
        
    } catch (error) {
        console.error('LỖI TẠO COMBO:', error.response); 
        let msg = error.response?.data?.message || 'Tạo Combo thất bại.';
        if (error.response?.status === 400 && error.response.data?.errors) {
            const errors = Object.values(error.response.data.errors).flat().join('; ');
            msg = `Lỗi dữ liệu: ${errors}`;
        }
        
        errorMessage.value = msg;
    } finally {
        isSaving.value = false;
    }
};
    
onMounted(fetchInitialData);
</script>
    
<template>
    <div class="card shadow-lg p-5 combo-create-form">
        <h3 class="fw-bold text-success mb-4"><i class="bi bi-plus-square-fill me-2"></i> Tạo Combo Mới</h3>
        
        <div v-if="isLoading && !errorMessage" class="text-center p-5">
            <div class="spinner-border text-success" role="status"></div>
            <p class="mt-2">Đang tải dữ liệu...</p>
        </div>

        <p v-else-if="errorMessage" class="alert alert-danger mt-2">{{ errorMessage }}</p>
        
        <form v-else @submit.prevent="handleCreateCombo">
            
            <div class="row">
                <div class="col-md-6">
                    <div class="mb-3">
                        <label for="name" class="form-label">Tên Combo (*)</label>
                        <input type="text" id="name" class="form-control" v-model="comboData.Name" required>
                    </div>
                    
                    <div class="mb-3 border rounded p-3 bg-light">
                        <label class="form-label d-block mb-1">Giá Combo Dự kiến (Đã giảm 11%)</label>
                        <p class="fs-4 fw-bold text-danger m-0">
                            {{ formatPrice(calculatedComboPrice) }}
                        </p>
                        <small class="text-muted">Tổng bán lẻ: {{ formatPrice(calculatedRetailValue) }} | Giảm 11%</small>
                    </div>
                    <div class="mb-3">
                        <label for="description" class="form-label">Mô tả</label>
                        <textarea id="description" class="form-control" v-model="comboData.Description" rows="3"></textarea>
                    </div>
                    <div class="mb-3">
                        <label for="imageFile" class="form-label">Ảnh Combo (*)</label>
                        <input type="file" id="imageFile" class="form-control" @change="handleFileChange" accept="image/*" required>
                        <small class="text-muted">Đây là ảnh đại diện Combo.</small>
                    </div>
                    <div class="mb-3" v-if="comboData.ImageFile">
                        <label class="form-label">Xem trước ảnh:</label>
                        <img :src="filePreview" alt="Preview" class="img-preview">
                    </div>
                </div>

                <div class="col-md-6">
                    <div class="mb-3">
                        <label class="form-label">Chọn các Món ăn trong Combo (*)</label>
                        
                        <div class="mb-2">
                            <label for="food-category-filter" class="form-label small text-muted d-block">Lọc theo Loại:</label>
                            <select id="food-category-filter" class="form-select form-select-sm" v-model="selectedCategoryId">
                                <option value="all">Tất cả món ăn</option>
                                <option v-for="cat in categories" :key="cat.id" :value="cat.id">{{ cat.name }}</option>
                            </select>
                        </div>

                        <div class="food-selection-list p-3 border rounded">
                            <p v-if="filteredFoods.length === 0" class="text-muted small m-0">Không có món ăn nào trong danh mục này.</p>
                            
                            <div v-for="food in filteredFoods" :key="food.id" class="food-item-row" :class="{'selected-food': comboData.SelectedFoods.includes(food.id)}">
                                
                                <input class="form-check-input" type="checkbox" :value="food.id" v-model="comboData.SelectedFoods" :id="'food-' + food.id">
                                
                                <div class="food-info flex-grow-1" @click.stop="toggleFoodSelection(food.id)">
                                    <img :src="food.imageUrl" alt="Food Image" class="food-thumb me-2">
                                    <label class="form-check-label flex-grow-1" :for="'food-' + food.id">
                                        <span class="fw-bold text-dark">{{ food.name }}</span> 
                                        <span class="text-danger small ms-2">({{ formatPrice(food.price) }})</span>
                                    </label>
                                </div>
                                <i class="bi bi-eye text-info view-detail-icon" @click.stop="openFoodDetail(food)"></i>
                            </div>
                            <small v-if="comboData.SelectedFoods.length === 0" class="text-danger d-block mt-2">Phải chọn ít nhất một món ăn.</small>
                        </div>
                    </div>
                </div>
            </div>
        
            <div class="d-flex justify-content-between mt-4">
                <button type="button" class="btn btn-outline-secondary" @click="router.push({ name: 'admin-combos' })">
                    <i class="bi bi-x-lg me-1"></i> Hủy
                </button>
                <button type="submit" class="btn btn-success text-white" :disabled="isSaving || comboData.SelectedFoods.length === 0 || !comboData.ImageFile">
                    <span v-if="isSaving" class="spinner-border spinner-border-sm me-2"></span>
                    <i v-else class="bi bi-box-arrow-in-down me-1"></i> Tạo Combo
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
                        <img :src="selectedFoodDetail.imageUrl" alt="Food Image" class="img-fluid rounded shadow-sm mb-3">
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
                        <i class="bi" :class="comboData.SelectedFoods.includes(selectedFoodDetail.id) ? 'bi-dash-circle' : 'bi-plus-circle'"></i>
                        {{ comboData.SelectedFoods.includes(selectedFoodDetail.id) ? 'Bỏ chọn' : 'Thêm vào Combo' }}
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
/* CSS Giữ nguyên */
.combo-create-form {
    background-color: #fff;
    border-radius: 12px;
    box-shadow: 0 4px 12px rgba(0, 0, 0, 0.08);
}
label.form-label {
    font-size: 1.1rem;
    font-weight: 600;
    color: #333;
}
input.form-control, textarea.form-control, select.form-select {
    font-size: 1.1rem;
    padding: 0.5rem 0.75rem;
}
.food-selection-list {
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
    flex-grow: 1;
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
}
.food-item-row:hover .view-detail-icon {
    opacity: 0.8;
}
.img-preview {
    max-height: 120px;
    border-radius: 6px;
}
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
.modal-lg .img-fluid {
    height: 200px;
    width: 100%;
    object-fit: cover;
    border-radius: 8px;
}
</style>