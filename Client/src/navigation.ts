export interface NavigationModel {
  title: string;
  key: string;
  icon: string;
  url?: string;
  role?: string;
  haveSubMenu: boolean;
  subMenus?: {
    title: string;
    url: string;
    icon?: string;
    role?: string;
    haveSubMenu?: boolean;
  }[];
}

export const navigations: NavigationModel[] = [
  // Dashboard (İzin gerekmez)
  {
    title: 'Dashboard',
    key: 'dashboard',
    url: '/admin/dashboard',
    icon: 'ri-dashboard-line',
    haveSubMenu: false
  },

  // Vehicles
  {
    title: 'Araç Yönetimi',
    key: 'vehicles',
    icon: 'ri-car-line',
    role: 'Vehicles.Read',
    haveSubMenu: true,
    subMenus: [
      { title: "Araç Listesi", url: "/admin/vehicles", icon: "ri-list-check", role: "Vehicles.Read", haveSubMenu: false },
      { title: "Yeni Araç Ekle", url: "/admin/vehicles/create-vehicle", icon: "ri-add-circle-line", role: "Vehicles.Create", haveSubMenu: false },
      { title: "Araç Modelleri", url: "/admin/vehicles/vehicle-models", icon: "ri-stack-line", role: "VehicleModels.Read", haveSubMenu: false },
      { title: "Araç Tipleri", url: "/admin/vehicles/vehicle-types", icon: "ri-caravan-line", role: "VehicleTypes.Read", haveSubMenu: false }
    ],
  },

  // Categories 
  {
    title: 'Kategoriler',
    key: 'categories',
    icon: 'ri-node-tree',
    role: 'Categories.Read',
    haveSubMenu: true,
    subMenus: [
      { title: 'Kategori Listesi', url: '/admin/categories', icon: 'ri-list-check', role: 'Categories.Read', haveSubMenu: false },
      { title: 'Kategori Ekle', url: '/admin/categories/category-create', icon: 'ri-add-circle-line', role: 'Categories.Create', haveSubMenu: false }
    ],
  },

  // PROTECTION PACKAGES 
  {
    title: 'Koruma Paketleri',
    key: 'protection-packages',
    icon: 'ri-shield-star-line',
    role: 'ProtectionPackage.Read',
    haveSubMenu: true,
    subMenus: [
      { title: 'Paket Listesi', url: '/admin/protection-packages', icon: 'ri-list-check', role: 'ProtectionPackage.Read', haveSubMenu: false },
      { title: 'Kapsamlar (Benefits)', url: '/admin/protection-packages/benefits', icon: 'ri-shield-check-line', role: 'ProtectionBenefit.Read', haveSubMenu: false },
      { title: 'Kapsam Kategorileri', url: '/admin/protection-packages/benefit-categories', icon: 'ri-price-tag-3-line', role: 'BenefitCategories.Read', haveSubMenu: false }
    ],
  },

  // Extras (Ekstralar)
  {
    title: 'Ekstralar',
    key: 'extras',
    icon: 'ri-service-line',
    role: 'Extras.Read',
    haveSubMenu: true,
    subMenus: [
      { title: 'Ekstra Listesi', url: '/admin/extras', icon: 'ri-list-check', role: 'Extras.Read', haveSubMenu: false },
      { title: 'Extra Selection', url: '/admin/extras/extra-selector', icon: 'ri-checklist-line', role: 'Extras.Read', haveSubMenu: false }
    ],
  },

  // Reservations
  {
    title: 'Rezervasyonlar',
    key: 'reservations',
    icon: 'ri-calendar-check-line',
    role: 'Reservations.Read',
    haveSubMenu: true,
    subMenus: [
      { title: 'Tüm Rezervasyonlar', url: '/admin/reservations', role: 'Reservations.Read', haveSubMenu: false },
      { title: 'Yeni Rezervasyon', url: '/admin/reservations/add', role: 'Reservations.Create', haveSubMenu: false },
      { title: 'Aktif Rezervasyonlar', url: '/admin/reservations/active', role: 'Reservations.Read', haveSubMenu: false }
    ],
  },
  // Anlık Kiralamalar (Rentals)
  {
    title: 'Anlık Kiralamalar',
    key: 'rentals',
    icon: 'ri-exchange-box-line',
    role: 'Rentals.Read',
    haveSubMenu: true,
    subMenus: [
      { title: 'Tüm Kiralamalar', url: '/admin/rentals', icon: 'ri-list-check', role: 'Rentals.Read', haveSubMenu: false },
      { title: 'Yeni Kiralama', url: '/admin/rentals/create', icon: 'ri-add-circle-line', role: 'Rentals.Create', haveSubMenu: false },
      { title: 'Aktif Kiralamalar', url: '/admin/rentals/active', role: 'Rentals.Read', haveSubMenu: false }
    ],
  },

  // Customers
  {
    title: 'Müşteriler',
    key: 'customers',
    icon: 'ri-group-line',
    role: 'Customers.Read',
    haveSubMenu: true,
    subMenus: [
      { title: 'Müşteri Listesi', url: '/admin/customers', icon: 'ri-list-check', role: 'Customers.Read', haveSubMenu: false },
      { title: 'Kara Liste', url: '/admin/customers/blacklist', icon: 'ri-forbid-2-line', role: 'Customers.Blacklist', haveSubMenu: false }
    ],
  },

  // Branches
  {
    title: 'Şubeler',
    key: 'branches',
    url: '/admin/branches',
    icon: 'ri-map-pin-user-line',
    role: 'Branches.Read',
    haveSubMenu: false,
  },

  // Roles
  {
    title: 'Roller & Yetkiler',
    key: 'roles',
    icon: 'ri-key-2-line',
    url: '/admin/roles',
    role: 'Roles.Read',
    haveSubMenu: false,
  },

  // Users
  {
    title: 'Kullanıcılar',
    key: 'users',
    icon: 'ri-user-settings-line',
    role: 'Users.Read',
    haveSubMenu: true,
    subMenus: [
      { title: 'Kullanıcı Listesi', url: '/admin/users', role: 'Users.Read' },
    ],
  }
];