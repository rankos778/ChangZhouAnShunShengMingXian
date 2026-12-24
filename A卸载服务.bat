@echo off
color 0e
@echo ==================================
@echo ���ѣ����Ҽ����ļ����ù���Ա��ʽ�򿪡�
@echo ==================================
@echo Start Remove ChangZhouAnShunShengMingXian

Net stop ChangZhouAnShunShengMingXian
sc delete ChangZhouAnShunShengMingXian
pause