<script setup>
import { ref, onMounted } from 'vue';
import axios from 'axios';
import { authGetters } from '@/stores/auth';
import OrderDetailsTable from './OrderDetailsTable.vue';

const orders = ref([]);
const isLoading = ref(true);
const errorMessage = ref('');

const selectedOrderId = ref(null);
const showDetailModal = ref(false);

const API_BASE_URL = 'https://localhost:7119'; // đổi theo backend của bạn
const API_ORDER_URL = `${API_BASE_URL}/api/Order/my-orders`;

// Hàm lấy headers với token
const getAuthHeaders = () => {
  const token = authGetters.token.value;
  return token ? { Authorization: `Bearer ${token}` } : {};
};

// Lấy danh sách đơn hàng của user
const fetchOrders = async () => {
  isLoading.value = true;
  errorMessage.value = '';
  try {
    const res = await axios.get(API_ORDER_URL, { headers: getAuthHeaders() });
    orders.value = res.data;
  } catch (err) {
    console.error(err);
    errorMessage.value = 'Không thể tải đơn hàng.';
  } finally {
    isLoading.value = false;
  }
};

// Mở modal chi tiết đơn hàng
const openDetail = (orderId) => {
  selectedOrderId.value = orderId;
  showDetailModal.value = true;
};

// Đóng modal
const closeDetail = () => {
  selectedOrderId.value = null;
  showDetailModal.value = false;
};

onMounted(fetchOrders);
</script>

<template>
  <div>
    <h3>Đơn hàng của tôi</h3>

    <div v-if="isLoading" class="py-4 text-center">Đang tải...</div>
    <div v-else-if="errorMessage" class="alert alert-danger">{{ errorMessage }}</div>
    <table v-else class="table table-striped">
      <thead>
        <tr>
          <th>ID</th>
          <th>Ngày đặt</th>
          <th>Tổng tiền</th>
          <th>Trạng thái</th>
          <th>Chi tiết</th>
        </tr>
      </thead>
      <tbody>
        <tr v-for="item in orders" :key="item.id">
          <td>#{{ item.id }}</td>
          <td>{{ new Date(item.createdAt).toLocaleString('vi-VN') }}</td>
          <td>{{ item.totalAmount.toLocaleString('vi-VN') }} ₫</td>
          <td>{{ item.status }}</td>
          <td>
            <button class="btn btn-sm btn-info" @click="openDetail(item.id)">Xem</button>
          </td>
        </tr>
      </tbody>
    </table>

    <!-- Modal chi tiết đơn hàng -->
    <div v-if="showDetailModal" class="mt-3">
      <OrderDetailsTable :order-id="selectedOrderId" :is-admin="false" />
      <button class="btn btn-secondary mt-2" @click="closeDetail">Đóng</button>
    </div>
  </div>
</template>

<style scoped>
h3 {
  margin-bottom: 20px;
}
</style>
