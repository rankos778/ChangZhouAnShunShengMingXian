@echo off
color 0e
@echo ==================================
@echo ���ѣ����Ҽ����ļ����ù���Ա��ʽ�򿪡�
@echo ==================================
@echo Start Install ChangZhouAnShunShengMingXian

sc create ChangZhouAnShunShengMingXian binPath=%~dp0ChangZhouAnShunShengMingXian.exe start= auto 
sc description ChangZhouAnShunShengMingXian "ChangZhouAnShunShengMingXian_ת�����"
Net Start ChangZhouAnShunShengMingXian
pause