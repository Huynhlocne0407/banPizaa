<script setup>
import { ref, onMounted, computed } from 'vue';
import axios from 'axios';
import { authGetters, authActions } from '@/stores/auth';
import OrderDetailsTable from '@/views/OrderDetailsTable.vue';

const orders = ref([]);
const isLoading = ref(true);
const errorMessage = ref('');

const selectedOrderId = ref(null);
const showDetailModal = ref(false);
const showStatusModal = ref(false);
const orderToUpdate = ref(null);
const newStatus = ref(0);

const API_ORDER_URL = '/api/Order'; 

const statusOptions = [
  { value: 0, text: 'Chờ xác nhận' },
  { value: 1, text: 'Đang xử lý' },
  { value: 2, text: 'Đang giao hàng' },
  { value: 3, text: 'Đã giao thành công' },
  { value: 4, text: 'Đã hủy' }
];

const getAuthHeaders = () => {
  const token = authGetters.token.value;
  return token ? { Authorization: `Bearer ${token}` } : {};
};

const getStatusText = (statusValue) => {
  switch (statusValue) {
    case 0: return { text: 'Chờ xác nhận', class: 'badge bg-warning text-dark' };
    case 1: return { text: 'Đang xử lý', class: 'badge bg-info text-dark' };
    case 2: return { text: 'Đang giao hàng', class: 'badge bg-primary' };
    case 3: return { text: 'Đã giao thành công', class: 'badge bg-success' };
    case 4: return { text: 'Đã hủy', class: 'badge bg-danger' };
    default: return { text: 'Không xác định', class: 'badge bg-secondary' };
  }
};

const fetchAllOrders = async () => {
  isLoading.value = true;
  try {
    const response = await axios.get(API_ORDER_URL, { headers: getAuthHeaders() });
    orders.value = response.data.map(item => ({
        ...item,
        Order: item.order || item.Order || item,
        UserFullName: item.userName || item.User?.fullName || 'Khách hàng'
    }));
  } catch (error) {
    errorMessage.value = 'Không thể tải đơn hàng. Lỗi Server 500.';
  } finally {
    isLoading.value = false;
  }
};

const deleteOrder = async (orderId) => {
  if (!confirm(`Xóa đơn hàng #${orderId}?`)) return;
  try {
    await axios.delete(`${API_ORDER_URL}/${orderId}`, { headers: getAuthHeaders() });
    alert('Đã xóa thành công.');
    fetchAllOrders();
  } catch (error) {
    alert('Lỗi khi xóa: ' + (error.response?.data?.message || 'Không có quyền'));
  }
};

const updateOrderStatus = async () => {
  try {
    await axios.put(`${API_ORDER_URL}/${orderToUpdate.value.id}`, 
      { Status: newStatus.value }, { headers: getAuthHeaders() }
    );
    alert('Cập nhật thành công');
    showStatusModal.value = false;
    fetchAllOrders();
  } catch (error) {
    alert('Cập nhật thất bại');
  }
};

const openStatusUpdateModal = (item) => {
  orderToUpdate.value = item.Order;
  newStatus.value = item.Order.status;
  showStatusModal.value = true;
};

onMounted(fetchAllOrders);
</script>

<template>
    <div class="card shadow-sm p-4 admin-order-management">
        <h3 class="fw-bold text-danger mb-4"><i class="bi bi-receipt me-2"></i> Quản lý Đơn hàng (Admin)</h3>

        <div v-if="isLoading" class="text-center p-5"><div class="spinner-border text-danger"></div></div>
        <div v-else class="table-responsive">
            <table class="table table-hover align-middle">
                <thead class="table-dark">
                    <tr>
                        <th>ID</th>
                        <th>Người đặt</th>
                        <th>Tổng tiền</th>
                        <th>Trạng thái</th>
                        <th>Thao tác</th>
                    </tr>
                </thead>
                <tbody>
                    <tr v-for="item in orders" :key="item.Order.id">
                        <td>#{{ item.Order.id }}</td>
                        <td>{{ item.UserFullName }}</td>
                        <td class="fw-bold text-danger">{{ Number(item.Order.totalAmount).toLocaleString() }} ₫</td>
                        <td><span :class="getStatusText(item.Order.status).class">{{ getStatusText(item.Order.status).text }}</span></td>
                        <td>
                            <button class="btn btn-sm btn-info text-white me-1" @click="selectedOrderId = item.Order.id; showDetailModal = true">
                                <i class="bi bi-eye"></i>
                            </button>
                            <button class="btn btn-sm btn-warning me-1" @click="openStatusUpdateModal(item)">
                                <i class="bi bi-pencil"></i>
                            </button>
                            <button class="btn btn-sm btn-danger" @click="deleteOrder(item.Order.id)">
                                <i class="bi bi-trash"></i>
                            </button>
                        </td>
                    </tr>
                </tbody>
            </table>
        </div>

        <div v-if="showDetailModal" class="modal-backdrop-custom">
            <div class="modal-custom modal-lg">
                <h4 class="fw-bold mb-4">Chi tiết Đơn hàng #{{ selectedOrderId }}</h4>
                <OrderDetailsTable :order-id="selectedOrderId" :is-admin="true" />
                <button class="btn btn-secondary mt-3" @click="showDetailModal = false">Đóng</button>
            </div>
        </div>

        <div v-if="showStatusModal && orderToUpdate" class="modal-backdrop-custom">
            <div class="modal-custom modal-sm">
                <h5 class="fw-bold mb-3">Trạng thái mới #{{ orderToUpdate.id }}</h5>
                <select class="form-select mb-3" v-model.number="newStatus">
                    <option v-for="opt in statusOptions" :key="opt.value" :value="opt.value">{{ opt.text }}</option>
                </select>
                <div class="d-flex justify-content-end gap-2">
                    <button class="btn btn-light" @click="showStatusModal = false">Hủy</button>
                    <button class="btn btn-warning" @click="updateOrderStatus">Lưu</button>
                </div>
            </div>
        </div>
    </div>
</template>

<style scoped>
/* Modal styles được giữ nguyên */
.modal-backdrop-custom {
    position: fixed; inset: 0; background: rgba(0,0,0,0.5);
    display: flex; justify-content: center; align-items: center; z-index: 1050;
}
.modal-custom { background: white; padding: 25px; border-radius: 10px; width: 90%; }
.modal-lg { max-width: 800px; }
.modal-sm { max-width: 400px; }
</style>