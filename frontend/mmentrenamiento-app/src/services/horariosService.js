import { api } from './api';

export const horariosService = {
  crearHorario: async (datos) => {
    const response = await api.post('/horarios/crear', datos);
    return response.data;
  },
  actualizarHorario: async (id, cupoMaximo) => {
    const response = await api.put(`/horarios/${id}`, { cupoMaximo });
    return response.data;
  },
  getHorarios: async () => {
    const response = await api.get('/horarios');
    return response.data;
  },
  crearHorariosMasivos: async (datos) => {
    const response = await api.post('/horarios/masivo', datos);
    return response.data;
  },
  configurarHorarioReducido: async (datos) => {
    const response = await api.post('/horarios/reducido', datos);
    return response.data;
  },
  ajustarHorarioFeriado: async (datos) => {
    const response = await api.put('/horarios/feriado/horario', datos);
    return response.data;
  },
  actualizarCupoFeriado: async (datos) => {
    const response = await api.put('/horarios/feriado/cupo', datos);
    return response.data;
  },
  cerrarDia: async (datos) => {
    const response = await api.post('/horarios/cerrar-dia', datos);
    return response.data;
  },
  reabrirDia: async (datos) => {
    const response = await api.post('/horarios/reabrir-dia', datos);
    return response.data;
  },
  getDiasEspeciales: async () => {
    const response = await api.get('/horarios/dias-especiales');
    return response.data;
  },
  getTurnosDelDia: async (fecha) => {
    const response = await api.get(`/horarios/fecha/${fecha}`);
    return response.data;
  },
  getGrillaFijos: async () => {
    const response = await api.get('/horarios/fijos');
    return response.data;
  },
  eliminarHorario: async (id) => {
    const response = await api.delete(`/horarios/${id}`);
    return response.data;
  }
};