# 💬 Realtime Chat System (Client-Server)

## 📋 Overview

Realtime Chat System là ứng dụng chat thời gian thực được xây dựng theo mô hình **Client-Server** sử dụng lập trình mạng (Socket Programming).

Hệ thống cho phép nhiều người dùng kết nối đồng thời và trao đổi tin nhắn tức thì, mô phỏng cách hoạt động của các ứng dụng chat hiện đại.

---

## 🚀 Key Features

- ⚡ **Realtime Messaging**: Gửi và nhận tin nhắn ngay lập tức
- 🔌 **Socket Programming**: Giao tiếp qua TCP/IP
- 👥 **Multi-client Support**: Nhiều client kết nối cùng lúc
- 📡 **Client-Server Architecture**: Tách biệt rõ server và client
- 🧵 **Multi-threading (Server)**: Xử lý nhiều kết nối đồng thời
- 📢 **Broadcast Messaging**: Gửi tin nhắn đến tất cả user
- 🔒 **Basic Connection Handling**: Quản lý kết nối và ngắt kết nối

---

## 🏗️ System Architecture

```bash
realtime-chat-system/
│── server/        # Xử lý kết nối và truyền tin
│── client/        # Ứng dụng chat phía người dùng
│── README.md
