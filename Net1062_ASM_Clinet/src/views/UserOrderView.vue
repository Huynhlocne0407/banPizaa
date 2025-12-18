<script setup>
import { ref, onMounted } from 'vue';
import axios from 'axios';
import { authGetters } from '@/stores/auth';
// 🔑 Import component bảng chi tiết đơn hàng
import OrderDetailsTable from './OrderDetailsTable.vue';

const API_BASE_URL = 'https://localhost:7119'; 
const orders = ref([]);
const isLoading = ref(true);

// --- 🔑 Logic cho Modal Chi tiết ---
const selectedOrderId = ref(null);
const showDetailModal = ref(false);

const openDetailModal = (id) => {
    selectedOrderId.value = id;
    showDetailModal.value = true;
};
// ----------------------------------

const getStatusLabel = (statusValue) => {
  switch (statusValue) {
    case 0: return { text: 'Chờ xác nhận', class: 'badge bg-warning text-dark' };
    case 1: return { text: 'Đang xử lý', class: 'badge bg-info text-dark' };
    case 2: return { text: 'Đang giao hàng', class: 'badge bg-primary' };
    case 3: return { text: 'Đã giao thành công', class: 'badge bg-success' };
    case 4: return { text: 'Đã hủy', class: 'badge bg-danger' };
    default: return { text: 'Không xác định', class: 'badge bg-secondary' };
  }
};

const getAuthHeaders = () => {
  const token = authGetters.token.value;
  return token ? { Authorization: `Bearer ${token}` } : {};
};

const fetchOrders = async () => {
  isLoading.value = true;
  try {
    const res = await axios.get(`${API_BASE_URL}/api/Order/my-orders`, {
      headers: getAuthHeaders()
    });
    orders.value = res.data;
  } catch (err) {
    console.error('Không thể tải đơn hàng:', err);
    orders.value = [];
  } finally {
    isLoading.value = false;
  }
};

onMounted(fetchOrders);
</script>

<template>
  <div class="card shadow-sm p-4">
    <h4 class="fw-bold mb-4 text-primary">
        <i class="bi bi-clock-history me-2"></i>Lịch sử đơn hàng
    </h4>
    
    <div v-if="isLoading" class="text-center text-muted py-5">
      <div class="spinner-border text-danger mb-2"></div>
      <p>Đang tải đơn hàng...</p>
    </div>

    <div v-else-if="orders.length === 0" class="alert alert-info text-center py-4">
      <i class="bi bi-info-circle me-2"></i> Bạn chưa có đơn hàng nào.
    </div>

    <div v-else class="table-responsive">
      <table class="table table-hover align-middle">
        <thead class="table-light">
          <tr>
            <th>Mã đơn</th>
            <th>Ngày đặt</th>
            <th>Tổng tiền</th>
            <th class="text-center">Trạng thái</th>
            <th class="text-end">Hành động</th>
          </tr>
        </thead>
        <tbody>
          <tr v-for="order in orders" :key="order.id">
            <td class="fw-bold">#{{ order.id }}</td>
            <td>{{ new Date(order.createdAt).toLocaleString('vi-VN') }}</td>
            <td class="text-danger fw-bold">{{ order.totalAmount.toLocaleString('vi-VN') }} ₫</td>
            <td class="text-center">
              <span :class="getStatusLabel(order.status).class">
                {{ getStatusLabel(order.status).text }}
              </span>
            </td>
            <td class="text-end">
                <button @click="openDetailModal(order.id)" 
                        class="btn btn-sm btn-primary">
                    <i class="bi bi-eye me-1"></i> Xem chi tiết
                </button>
            </td>
          </tr>
        </tbody>
      </table>
    </div>

    <div v-if="showDetailModal" class="modal-backdrop-custom">
      <div class="modal-custom modal-lg animate__animated animate__fadeInDown">
        <div class="d-flex justify-content-between align-items-center mb-4 border-bottom pb-2">
            <h4 class="fw-bold text-dark mb-0">Chi tiết đơn hàng #{{ selectedOrderId }}</h4>
            <button class="btn-close" @click="showDetailModal = false"></button>
        </div>
        
        <OrderDetailsTable :order-id="selectedOrderId" :is-admin="false" />
        
        <div class="text-end mt-4">
            <button class="btn btn-secondary px-4" @click="showDetailModal = false">Đóng</button>
        </div>
      </div>
    </div>
  </div>
</template>

<style scoped>
.badge {
    padding: 0.5em 0.8em;
    font-weight: 500;
}

/* Logic CSS cho Modal */
.modal-backdrop-custom {
  position: fixed;
  inset: 0;
  background: rgba(0, 0, 0, 0.6);
  backdrop-filter: blur(4px);
  z-index: 1060; 
  display: flex;
  justify-content: center;
  align-items: center;
}

.modal-custom {
  background: white;
  padding: 30px;
  border-radius: 15px;
  width: 95%; 
  max-width: 800px;
  box-shadow: 0 10px 30px rgba(0, 0, 0, 0.3);
  max-height: 90vh;
  overflow-y: auto;
}
</style>