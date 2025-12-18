<script setup>
import { ref, computed, onMounted } from 'vue';
import { useRouter, useRoute } from 'vue-router';
import axios from 'axios';
import { authGetters } from '@/stores/auth';

const route = useRoute();
const router = useRouter();

const productId = parseInt(route.params.id);
const product = ref(null);
const reviews = ref([]);

const newReview = ref({
  Rating: 5,
  Comment: '',
});

const isLoading = ref(true);
const isSubmittingReview = ref(false);

const API_BASE_URL = 'https://localhost:7119';
const API_FOODS_URL = '/api/Foods';
const API_REVIEWS_URL = '/api/Reviews';
const API_CART_URL = '/api/Carts';

const isAuthenticated = computed(() => authGetters.isAuthenticated.value);
const currentUserId = computed(() => authGetters.user.value?.id || null);

const getAuthHeaders = () => {
  const token = localStorage.getItem('authToken');
  return token ? { Authorization: `Bearer ${token}` } : {};
};

// ---------------------- Tính trung bình sao ----------------------
const averageRating = computed(() => {
  if (reviews.value.length === 0) return 0;
  const total = reviews.value.reduce((sum, r) => sum + r.rating, 0);
  return total / reviews.value.length;
});

// ---------------------- Sort review theo ngày ----------------------
const sortedReviews = computed(() => {
  return [...reviews.value].sort(
    (a, b) => new Date(b.createdAt) - new Date(a.createdAt)
  );
});

// ---------------------- Format ảnh & ngày ----------------------
const formatImage = (imgPath) => {
  if (!imgPath) return "/Img/default.png";
  return imgPath.startsWith('/') ? `${API_BASE_URL}${imgPath}` : `${API_BASE_URL}/${imgPath}`;
};

const formatDate = (dateString) => {
  if (!dateString) return '';
  return new Date(dateString).toLocaleDateString('vi-VN');
};

// ---------------------- Lấy chi tiết sản phẩm ----------------------
const fetchProductDetails = async () => {
  isLoading.value = true;
  try {
    const res = await axios.get(`${API_FOODS_URL}/${productId}`);
    product.value = res.data;
  } catch (err) {
    console.error(err);
    alert('Không tìm thấy sản phẩm.');
    router.push('/');
  } finally {
    isLoading.value = false;
  }
};

// ---------------------- Lấy review ----------------------
const fetchReviews = async () => {
  try {
    const res = await axios.get(`${API_REVIEWS_URL}/product/${productId}`);
    reviews.value = res.data;
  } catch (err) {
    console.error("Lỗi tải review:", err);
  }
};

// ---------------------- Gửi Review ----------------------
const handleSubmitReview = async () => {
  if (!isAuthenticated.value) {
    alert("Bạn cần đăng nhập để đánh giá.");
    router.push("/login");
    return;
  }

  if (!newReview.value.Comment || newReview.value.Rating === 0) {
    alert('Vui lòng nhập nội dung & chọn điểm đánh giá.');
    return;
  }

  isSubmittingReview.value = true;

  try {
    const payload = {
      ProductId: productId,
      Rating: newReview.value.Rating,
      Comment: newReview.value.Comment,
    };

    const res = await axios.post(API_REVIEWS_URL, payload, {
      headers: getAuthHeaders(),
    });

    reviews.value.push(res.data);
    newReview.value.Comment = '';
    newReview.value.Rating = 5;
    alert("Gửi đánh giá thành công!");
  } catch (err) {
    console.error(err);
    alert("Gửi đánh giá thất bại!");
  } finally {
    isSubmittingReview.value = false;
  }
};

// ---------------------- Thêm sản phẩm vào giỏ hàng ----------------------
const handleAddToCart = async () => {
  if (!isAuthenticated.value) {
    alert("Bạn cần đăng nhập trước!");
    router.push("/login");
    return;
  }

  const userIdValue = currentUserId.value;
  if (!userIdValue) {
    alert("Không tìm thấy thông tin người dùng!");
    return;
  }

  const payload = {
    userId: userIdValue,
    productId: product.value.id,
    quantity: 1,
  };

  try {
    await axios.post(API_CART_URL, payload, {
      headers: getAuthHeaders()
    });
    alert(`Đã thêm '${product.value.name}' vào giỏ hàng!`);
  } catch (err) {
    console.error(err);
    alert("Không thể thêm vào giỏ hàng!");
  }
};

// ---------------------- Mounted ----------------------
onMounted(() => {
  fetchProductDetails();
  fetchReviews();
});
</script>

<template>
  <div class="product-detail container mt-4">

    <!-- Loading -->
    <div v-if="isLoading" class="text-center p-5">
      <div class="spinner-border text-danger"></div>
      <p>Đang tải chi tiết sản phẩm...</p>
    </div>

    <!-- Product Content -->
    <div v-else-if="product">
      <button class="btn btn-outline-secondary mb-4" @click="router.go(-1)">
        <i class="bi bi-arrow-left"></i> Quay lại
      </button>

      <div class="row">
        <!-- Ảnh -->
        <div class="col-md-5 mb-4">
          <img :src="formatImage(product.imageUrl)" class="img-fluid rounded shadow-sm detail-img" :alt="product.name" />
        </div>

        <!-- Thông tin sản phẩm -->
        <div class="col-md-7 ps-md-5">
          <h1 class="fw-bold display-6">{{ product.name }}</h1>

          <div class="d-flex align-items-center mt-3 mb-4">
            <span class="badge bg-warning text-dark fs-6 me-3">{{ averageRating.toFixed(1) }} ★</span>
            <span class="text-muted">({{ reviews.length }} đánh giá)</span>
          </div>

          <p class="h3 text-danger fw-bold mt-3">{{ product.price.toLocaleString('vi-VN') }} ₫</p>

          <button class="btn btn-danger btn-lg mt-4" @click="handleAddToCart">
            <i class="bi bi-cart-plus me-2"></i> Thêm vào giỏ
          </button>
        </div>
      </div>

      <!-- Mô tả -->
      <div class="row mt-5">
        <div class="col-12">
          <h4 class="fw-bold border-bottom pb-2">Mô tả</h4>
          <p>{{ product.description || 'Chưa có mô tả.' }}</p>
        </div>
      </div>

      <!-- Đánh giá -->
      <div class="row mt-5">
        <div class="col-12">
          <h4 class="fw-bold border-bottom pb-2">Đánh giá ({{ reviews.length }})</h4>

          <!-- Form gửi review -->
          <div class="card p-4 shadow-sm mb-4">
            <h5 class="fw-bold">Gửi đánh giá của bạn</h5>

            <div class="d-flex align-items-center mb-3">
              <label class="me-3">Xếp hạng:</label>
              <select v-model.number="newReview.Rating" class="form-select w-auto">
                <option :value="5">5 sao</option>
                <option :value="4">4 sao</option>
                <option :value="3">3 sao</option>
                <option :value="2">2 sao</option>
                <option :value="1">1 sao</option>
              </select>
            </div>

            <textarea v-model="newReview.Comment" class="form-control mb-3" rows="3"
                      placeholder="Viết nhận xét..." :disabled="isSubmittingReview || !isAuthenticated">
            </textarea>

            <button class="btn btn-primary" @click="handleSubmitReview" 
                    :disabled="isSubmittingReview || !newReview.Comment">
              Gửi Đánh giá
            </button>

            <small v-if="!isAuthenticated" class="text-muted">Vui lòng đăng nhập.</small>
          </div>

          <!-- List review -->
          <div v-if="reviews.length === 0" class="alert alert-info">Chưa có đánh giá nào.</div>
          <div v-else class="reviews-list">
            <div v-for="review in sortedReviews" :key="review.id" class="card p-3 mb-3">
              <div class="d-flex justify-content-between">
                <h6 class="fw-bold">{{ review.userName || "Người dùng" }}</h6>
                <small>{{ formatDate(review.createdAt) }}</small>
              </div>
              <div class="mb-2">
                <span v-for="i in 5" :key="i" class="star" :class="{ filled: i <= review.rating }">★</span>
              </div>
              <p>{{ review.comment }}</p>
            </div>
          </div>

        </div>
      </div>
    </div>

    <!-- Không tìm thấy -->
    <div v-else class="alert alert-warning text-center">Không tìm thấy sản phẩm.</div>
  </div>
</template>


<style scoped>
.product-detail .container {
    max-width: 1200px;
}

.reviews-list .card {
    border-radius: 12px;
    padding: 16px;
}

.star {
    color: #ccc;
}
.star.filled {
    color: #ffcc00;
}
</style>
