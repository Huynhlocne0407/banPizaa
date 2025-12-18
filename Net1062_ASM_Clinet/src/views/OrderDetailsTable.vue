<script setup>
import { ref, onMounted, watch } from 'vue';
import axios from 'axios';
import { authGetters } from '@/stores/auth';

const props = defineProps({
  orderId: [Number, String],
  isAdmin: Boolean
});

const details = ref([]);
const isLoading = ref(false);

// 🔑 SỬA ĐÚNG LINK API: Gọi vào Order Controller thay vì OrderDetail
const API_BASE_URL = 'https://localhost:7119'; 
const API_URL = `${API_BASE_URL}/api/Order`;

const fetchOrderDetails = async () => {
  if (!props.orderId) return;
  isLoading.value = true;
  try {
    const token = authGetters.token.value;
    const response = await axios.get(`${API_URL}/${props.orderId}`, {
      headers: { Authorization: `Bearer ${token}` }
    });

    // 🔑 FIX MAPPING: Backend trả về { order: {...}, userName: "..." }
    // Chúng ta cần lấy danh sách chi tiết từ trong object order
    const orderData = response.data.order || response.data.Order || response.data;
    details.value = orderData.orderDetails || [];
    
  } catch (error) {
    console.error("Lỗi tải chi tiết:", error);
    details.value = [];
  } finally {
    isLoading.value = false;
  }
};

onMounted(fetchOrderDetails);
watch(() => props.orderId, fetchOrderDetails);
</script>

<template>
  <div class="order-details-table">
    <div v-if="isLoading" class="text-center p-3">Đang tải chi tiết...</div>
    <table v-else class="table table-sm table-bordered">
      <thead class="table-light">
        <tr>
          <th>Sản phẩm</th>
          <th class="text-center">SL</th>
          <th class="text-end">Đơn giá</th>
          <th class="text-end">Thành tiền</th>
        </tr>
      </thead>
      <tbody>
        <tr v-for="item in details" :key="item.id">
          <td>{{ item.productName || 'Sản phẩm #' + item.productId }}</td>
          <td class="text-center">{{ item.quantity }}</td>
          <td class="text-end">{{ item.unitPrice.toLocaleString() }} ₫</td>
          <td class="text-end fw-bold">{{ (item.unitPrice * item.quantity).toLocaleString() }} ₫</td>
        </tr>
      </tbody>
    </table>
  </div>
</template>